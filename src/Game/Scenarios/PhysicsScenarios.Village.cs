using System;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Scenarios of the village: whether a truck gets around it, and whether its roads are closed as they claim.</summary>
public partial class PhysicsScenarios
{
    /// <summary>Within the 200 s that test-physics.cmd gives the whole run.</summary>
    private const float VillageLapEndsAt = 180;
    private const float VillageDescentEndsAt = 40;
    private const float VillageSpeed = 8;
    private const float VillageLapDescentSpeed = 6;
    private const float VillageSideAcceleration = 2;
    private const float VillageLookAhead = 4;
    private const float VillageBrakingDistance = 15;
    /// <summary>Sight line over the road: lower than the walls, higher than the suspension moves the truck.</summary>
    private const float EyeHeight = 0.8f;
    /// <summary>With something lower than this above the road, the chase camera would sit above it, away from the truck.</summary>
    private const float ClearHeight = 7;
    private const float TruckWidth = 2.1f;

    private static readonly string[] VillageLaps = ["Vilarejo vazio", "Vilarejo cheio"];

    private Node3D Village => GetNode<Node3D>("Village");
    private Curve3D VillageLapPath => GetNode<Path3D>("Village/LapPath").Curve;
    private Road[] VillageRoads => [.. GetNode("Village/Roads").GetChildren().Cast<Road>()];

    private void LaunchVillage()
    {
        foreach (var name in VillageLaps)
            Launch(name, VillageSpot("Start"), DriveAroundVillage, full: name == "Vilarejo cheio", endsAt: VillageLapEndsAt);
        foreach (var gear in new[] { 4, 2 })
            Launch($"Descida do vilarejo em {gear}ª", VillageSpot("Descent"), d => d.Time < SettledAt || IsBelowDescent(d.Truck.GlobalPosition)
                ? new(Brake: 1)
                : new(d.ThrottleFor(DescentSpeed), d.BrakeFor(DescentSpeed), ManualGear: gear), full: true, endsAt: VillageDescentEndsAt);
    }

    private Transform3D VillageSpot(string name) => GetNode<Marker3D>($"Village/Spots/{name}").GlobalTransform;

    private bool IsBelowDescent(Vector3 position) => Village.ToLocal(position).Y < 0.2f;

    private float LapProgress(Vector3 position) => VillageLapPath.GetClosestOffset(Village.ToLocal(position));

    /// <summary>Drives as a careful player: slow into the curves, and in a low gear downhill.</summary>
    private TruckCommands DriveAroundVillage(TestDrive drive)
    {
        var progress = LapProgress(drive.Truck.GlobalPosition);
        if (drive.Time < SettledAt || progress > VillageLapPath.GetBakedLength() - 5) return new(Brake: 1);

        Vector3 At(float ahead) => VillageLapPath.SampleBaked(progress + ahead);
        var isDescending = At(3).Y - At(0).Y < -0.2f;
        var speed = isDescending ? VillageLapDescentSpeed : VillageSpeed;
        for (var ahead = 0f; ahead < VillageBrakingDistance; ahead++)
        {
            var turn = Mathf.Abs(Recording.Flat(At(ahead + 2) - At(ahead)).AngleTo(Recording.Flat(At(ahead + 4) - At(ahead + 2))));
            if (turn > 0.01f) speed = Mathf.Min(speed, Mathf.Sqrt(VillageSideAcceleration * 2 / turn));
        }

        var target = Village.ToGlobal(At(VillageLookAhead));
        return new(drive.ThrottleFor(speed), drive.BrakeFor(speed), CurveLine.SteeringToward(drive.Truck, Recording.Flat(target)),
            ManualGear: isDescending ? 2 : null);
    }

    private void CheckVillage()
    {
        CheckVillageLapPath();
        foreach (var name in VillageLaps) CheckVillageLap(name);
        CheckVillageDescent();
        foreach (var road in VillageRoads)
        {
            CheckRoadEnds(road);
            CheckRoadSides(road);
        }
    }

    private void CheckVillageLapPath()
    {
        var path = Enumerable.Range(0, (int)VillageLapPath.GetBakedLength()).Select(m => VillageLapPath.SampleBaked(m)).ToArray();
        float Covered(string road) => path.Count(p => GetNode<Road>($"Village/Roads/{road}").DistanceFromEdge(p) < 0);

        Check("Vilarejo: trajeto curto", path.Length, m => m < 800, "m");
        foreach (var road in new[] { "Avenue", "NarrowStreet", "Climb", "DirtRoad", "Descent" })
            Check($"Vilarejo: o trajeto passa por {road}", Covered(road), m => m > 40, "m");
        var grades = path.Zip(path.Skip(1), (a, b) => (b.Y - a.Y) / Recording.Flat(b - a).Length()).ToArray();
        Check("Vilarejo: subida íngreme", grades.Max() * 100, g => g > 15, "%");
        Check("Vilarejo: descida íngreme", -grades.Min() * 100, g => g > 15, "%");
    }

    private void CheckVillageLap(string name)
    {
        var lap = Drive(name).Between(1, VillageLapEndsAt);
        var progress = lap.Samples.Select(s => LapProgress(s.Position)).ToArray();
        Check($"{name}: completa o trajeto", VillageLapPath.GetBakedLength() - progress[^1], m => m < 6, "m até o fim");
        // Any shortcut shows as a jump, so the truck passed by every stretch.
        Check($"{name}: não pula trechos", progress.Zip(progress.Skip(1), (a, b) => Math.Abs(b - a)).Max(), m => m < 1, "m de um quadro ao outro");
        Check($"{name}: rodas fora da via", lap.Samples.Count(s => s.HasLeftRoad), count => count == 0, "quadros");
        Check($"{name}: rodas em piso sem tipo", lap.Samples.Count(s => s.Wheels.Any(w => w.Load > 0 && w.Surface is null)), count => count == 0, "quadros");
        Check($"{name}: inclinação lateral", lap.Samples.Max(s => s.RollDegrees), degrees => degrees < 10, "graus");
        Check($"{name}: tempo até o fim", lap.Samples.TakeWhile(s => LapProgress(s.Position) < VillageLapPath.GetBakedLength() - 6).Last().Time, s => s < VillageLapEndsAt - 5, "s");
    }

    private void CheckVillageDescent()
    {
        var fadeStartsAt = _drives[0].Truck.Spec.BrakeFadeStartC;
        foreach (var gear in new[] { 4, 2 })
        {
            var drive = Drive($"Descida do vilarejo em {gear}ª");
            var descent = new Recording([.. drive.Samples.TakeWhile(s => !IsBelowDescent(s.Position))]);
            Check($"Descida do vilarejo em {gear}ª: para embaixo", IsBelowDescent(drive.Samples[^1].Position) ? drive.Samples[^1].Speed : float.MaxValue, s => s < 0.3f, "m/s");
            Check($"Descida do vilarejo em {gear}ª: velocidade máxima", descent.TopSpeed, s => s < DescentSpeed + 1.5f, "m/s");
            Check($"Descida do vilarejo em {gear}ª: freio", descent.HottestBrakeC,
                c => gear == 4 ? c > fadeStartsAt * 1.1f : c < fadeStartsAt * 0.8f, $"°C, perde força a partir de {fadeStartsAt}");
        }
    }

    private void CheckRoadEnds(Road road)
    {
        foreach (var (kind, position, outward) in road.Ends)
        {
            var name = $"Vilarejo: {road.Name}, extremidade em ({position.X:0}, {position.Z:0})";
            var leadsSomewhere = IsOnAnotherRoad(road, position + outward)
                || HitInVillage(position + Vector3.Up * EyeHeight, outward * 6) == GetNode("Village/PowerPlant/Body");
            Check($"{name}, marcada como {(kind == RoadEnd.Connected ? "conectada" : "inacabada")}", leadsSomewhere ? 1 : 0,
                leads => leads == (kind == RoadEnd.Connected ? 1 : 0), "continuações");
            var ground = HitInVillage(position + outward * 3 + Vector3.Up * EyeHeight, Vector3.Down * 2);
            Check($"{name}: piso definido adiante", ground is not null && Surface.Of(ground) is not null ? 1 : 0, found => found == 1, "pisos");
        }
    }

    private void CheckRoadSides(Road road)
    {
        const float Step = 0.5f;
        var offsets = Enumerable.Range(0, (int)(road.Length / Step) + 1).Select(i => i * Step).ToArray();
        Vector3 ToTheSide(float offset, float distance) => road.HeadingAt(offset).Cross(Vector3.Up) * distance;

        var widestGap = 0f;
        foreach (var side in new[] { -1, 1 })
        {
            var gap = 0f;
            foreach (var offset in offsets)
            {
                var center = road.CenterAt(offset);
                var reach = ToTheSide(offset, side * (road.Width / 2 + 2));
                var isClosed = IsOnAnotherRoad(road, center + reach) || HitInVillage(center + Vector3.Up * EyeHeight, reach) is not null;
                gap = isClosed ? 0 : gap + Step;
                widestGap = Mathf.Max(widestGap, gap);
            }
        }

        var covered = offsets.Count(offset => new[] { -0.4f, 0, 0.4f }.Any(across => HitInVillage(
            road.CenterAt(offset) + ToTheSide(offset, across * road.Width) + Vector3.Up * EyeHeight, Vector3.Up * ClearHeight) is not null));

        Check($"Vilarejo: {road.Name}, maior abertura nas laterais", widestGap, m => m < TruckWidth, "m");
        Check($"Vilarejo: {road.Name}, cobertura baixa sobre a via", covered, count => count == 0, "pontos");
    }

    /// <summary>Looks for the pavement itself, as the walls were built from what the roads claim to cover.</summary>
    private bool IsOnAnotherRoad(Road road, Vector3 point) =>
        HitInVillage(point + Vector3.Up * EyeHeight, Vector3.Down * 2) is Node ground && ground.GetParent() is Road other && other != road;

    /// <summary>What a straight line meets first, from a point of the village.</summary>
    private GodotObject? HitInVillage(Vector3 from, Vector3 reach)
    {
        var start = Village.ToGlobal(from);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(start, start + reach));
        return hit.Count == 0 ? null : hit["collider"].AsGodotObject();
    }
}
