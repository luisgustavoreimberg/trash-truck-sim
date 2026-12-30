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
    private const string BlockedAvenue = "Avenida contra o bloqueio cheio";
    private const float BlockedApproach = 40;
    private const float BlockedEndsAt = 20;
    /// <summary>Gap between the rays that look for an opening in a barrier, and the widest opening that still counts as closed.</summary>
    private const float RoadworkStep = 0.25f;
    private const float MaxRoadworkOpening = 0.5f;
    /// <summary>The barrier has to stand within this distance of the end of the road, and not past it.</summary>
    private const float RoadworkReach = 4;
    /// <summary>How far a collision shape may stick out past the visible mesh around it.</summary>
    private const float MeshMargin = 0.3f;

    private const string BrakingIntoDirt = "Freando do asfalto para a terra";
    /// <summary>Before the joint at the top of the climb, in m: the truck is still braking when it is all on dirt.</summary>
    private const float BrakesBeforeDirt = 3.2f;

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
        Launch(BrakingIntoDirt, ApproachToDirt(), BrakeIntoDirt, endsAt: EndsAt);
        Launch(BlockedAvenue, ApproachToBlockedAvenue(), d => d.Time < SettledAt ? new(Brake: 1) : new(Throttle: 1), full: true, endsAt: BlockedEndsAt);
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
        CheckBlockedAvenue();
        CheckVillageSurfaces();
        CheckSurfaceChange();
        CheckVillageShapes();
    }

    private void CheckVillageSurfaces()
    {
        foreach (var road in VillageRoads)
        {
            var expected = road.Name == "DirtRoad" ? Dirt : Asphalt;
            // Away from the ends, where another road may have begun, and from the joints between the 1 m pieces of
            // pavement: a ray exactly on a joint can slip through it.
            var wrong = Enumerable.Range(1, (int)road.Length - 2).Select(meter => meter + 0.4f).SelectMany(offset => new[] { -0.45f, 0, 0.45f }
                    .Select(across => road.CenterAt(offset) + road.HeadingAt(offset).Cross(Vector3.Up) * across * road.Width))
                .Select(point => HitInVillage(point + Vector3.Up * EyeHeight, Vector3.Down * 2))
                .Where(ground => ground is not Node node || !node.IsInGroup("roadwork_barrier"))
                .Count(ground => ground is null || Surface.Of(ground) != expected);
            Check($"Vilarejo: {road.Name}, pontos sem o piso {expected.DisplayName}", wrong, count => count == 0, "pontos");
            Check($"Vilarejo: {road.Name}, pavimentos com a cor do piso", road.GetChildren().OfType<CsgPolygon3D>().Count(p => p.Material == expected.Material),
                count => count == 1, "pavimentos");
        }

        // Brightness, not only hue, as fog and distance wash the hue out and not everyone sees it.
        static float Brightness(Surface surface) => surface.Material.AlbedoColor.SrgbToLinear().Luminance + 0.05f;
        Check("Vilarejo: contraste entre terra e asfalto", Brightness(Dirt) / Brightness(Asphalt), ratio => ratio > 2, "vezes");
    }

    /// <summary>Each wheel takes the surface under it, and going from one to the other is felt in the grip, not as a bump.</summary>
    private void CheckSurfaceChange()
    {
        bool IsAllOn(Sample s, Surface surface) => s.Wheels.All(w => w.Surface == surface);
        foreach (var name in VillageLaps)
        {
            var lap = Drive(name).Samples;
            bool IsAcross(Sample s) => s.Wheels.Any(w => w.Surface == Asphalt) && s.Wheels.Any(w => w.Surface == Dirt);
            Check($"{name}: rodas da frente na terra e de trás no asfalto", lap.Count(s => s.Wheels.All(w => w.Surface == (w.IsFront ? Dirt : Asphalt))), count => count > 0, "quadros");
            Check($"{name}: rodas da frente no asfalto e de trás na terra", lap.Count(s => s.Wheels.All(w => w.Surface == (w.IsFront ? Asphalt : Dirt))), count => count > 0, "quadros");

            // One step before the change is included, so that the jump into it counts.
            var changes = lap.Zip(lap.Skip(1)).Where(pair => IsAcross(pair.First) || IsAcross(pair.Second)).ToArray();
            if (changes.Length == 0) continue;
            Check($"{name}: tranco na troca de piso", changes.Max(pair => pair.First.Wheels.Zip(pair.Second.Wheels, (a, b) => Math.Abs(b.Compression - a.Compression)).Max()) * 1000,
                mm => mm < 5, "mm de mola em um quadro");
            Check($"{name}: velocidade na troca de piso", changes.Max(pair => (pair.Second.Velocity - pair.First.Velocity).Length()), s => s < 0.05f, "m/s em um quadro");
        }

        var braking = Drive(BrakingIntoDirt).Samples.Where(s => s.Commands.Brake == 1 && s.Time > SettledAt && s.Speed > 1).ToArray();
        // The first moments on each surface are left out: the brakes and the body are still settling.
        const int SettlingFrames = 6;
        float Deceleration(Surface surface)
        {
            var stretch = braking.Where(s => IsAllOn(s, surface)).Skip(SettlingFrames).ToArray();
            return stretch.Length < 4 ? 0 : (stretch[0].ForwardSpeed - stretch[^1].ForwardSpeed) / (stretch[^1].Time - stretch[0].Time);
        }
        Check($"{BrakingIntoDirt}: desaceleração no asfalto", Deceleration(Asphalt), a => a > 3, "m/s²");
        Check($"{BrakingIntoDirt}: desaceleração na terra", Deceleration(Dirt) / Deceleration(Asphalt), r => r is > 0.4f and < 0.8f, "vezes a do asfalto");
    }

    private Road DirtRoad => GetNode<Road>("Village/Roads/DirtRoad");

    /// <summary>At the bottom of the road that climbs to the dirt, far enough back to gain speed.</summary>
    private Transform3D ApproachToDirt()
    {
        var climb = GetNode<Road>("Village/Roads/Climb");
        return Village.GlobalTransform * new Transform3D(Basis.LookingAt(climb.HeadingAt(0)), climb.CenterAt(1));
    }

    private TruckCommands BrakeIntoDirt(TestDrive drive)
    {
        var distance = (DirtRoad.CenterAt(0) - Village.ToLocal(drive.Truck.GlobalPosition)).Dot(DirtRoad.HeadingAt(0));
        return drive.Time < SettledAt || distance < BrakesBeforeDirt ? new(Brake: 1) : new(drive.ThrottleFor(VillageSpeed));
    }

    /// <summary>A loaded truck that speeds up for 40 m and meets the barrier must stop before the end of the avenue.</summary>
    private void CheckBlockedAvenue()
    {
        var drive = Drive(BlockedAvenue);
        var (end, outward) = UnfinishedAvenueEnd();
        Check($"{BlockedAvenue}: velocidade antes do bloqueio", drive.Between(0, BlockedEndsAt).TopSpeed, s => s >= 5, "m/s");
        // The origin is in the middle of the truck, so a truck that touched the barrier has it a few meters before the end.
        Check($"{BlockedAvenue}: chega ao bloqueio e não passa", drive.Samples.Max(s => (Village.ToLocal(s.Position) - end).Dot(outward)),
            beyond => beyond is > -5 and < 0, "m além do fim da via");
        Check($"{BlockedAvenue}: fica parado nele", drive.Samples[^1].Speed, s => s < 0.3f, "m/s");
    }

    /// <summary>Every collision shape of the village has a visible mesh around it, so no wall can be invisible.</summary>
    private void CheckVillageShapes()
    {
        var shapes = Village.FindChildren("*", "CollisionShape3D", true, false).Cast<CollisionShape3D>().ToArray();
        var unseen = shapes.Where(shape => !HasVisibleMeshAround(shape)).ToArray();
        foreach (var shape in unseen) GD.Print($"Sem malha visível: {shape.GetPath()}");
        Check("Vilarejo: formas de colisão encontradas", shapes.Length, count => count > 0, "formas");
        Check("Vilarejo: formas de colisão sem malha visível", unseen.Length, count => count == 0, "formas");
    }

    private static bool HasVisibleMeshAround(CollisionShape3D shape)
    {
        if (shape.Shape is null) return false;
        // The mesh belongs to the same body, or is the body's parent (as the trees, whose trunks are only part of them).
        var body = shape.GetParent();
        var meshes = body.GetChildren().OfType<MeshInstance3D>().Concat(new Node[] { body, body.GetParent() }.OfType<MeshInstance3D>());

        // Walls and terrain spread over the whole village, so a box around them hides nothing: they must be the mesh itself.
        if (body.GetChildren().OfType<CollisionShape3D>().Any(s => s.Shape is ConcavePolygonShape3D))
            return shape.Shape is ConcavePolygonShape3D solid
                && meshes.Any(mesh => mesh.IsVisibleInTree() && mesh.GlobalTransform.IsEqualApprox(shape.GlobalTransform)
                    && solid.GetFaces().ToHashSet().IsSubsetOf(mesh.Mesh.GetFaces()));

        var shapeBox = shape.GlobalTransform * shape.Shape.GetDebugMesh().GetAabb();
        return meshes.Any(mesh => mesh.IsVisibleInTree() && mesh.Mesh is { } visible
            && (mesh.GlobalTransform * visible.GetAabb()).Grow(MeshMargin).Encloses(shapeBox));
    }

    /// <summary>Widest opening, in m, between the walls on a line at eye height that meets no roadwork barrier.</summary>
    private float WidestRoadworkOpening(Road road, Vector3 end, Vector3 outward)
    {
        var lateral = outward.Cross(Vector3.Up);
        var half = road.Width / 2 + VillageBuilder.WallGap;
        var widest = 0f;
        var open = 0;
        for (var offset = -half; offset <= half + 0.001f; offset += RoadworkStep)
        {
            var from = end - outward * RoadworkReach + lateral * offset + Vector3.Up * EyeHeight;
            if (HitInVillage(from, outward * RoadworkReach) is Node hit && hit.IsInGroup("roadwork_barrier")) open = 0;
            else widest = Mathf.Max(widest, ++open * RoadworkStep);
        }
        return widest;
    }

    private (Vector3 Position, Vector3 Outward) UnfinishedAvenueEnd()
    {
        var (_, position, outward) = GetNode<Road>("Village/Roads/Avenue").Ends.Last();
        return (position, outward);
    }

    /// <summary>Starts 40 m short of the avenue's unfinished end, facing it.</summary>
    private Transform3D ApproachToBlockedAvenue()
    {
        var (position, outward) = UnfinishedAvenueEnd();
        return Village.GlobalTransform * new Transform3D(Basis.LookingAt(outward), position - outward * BlockedApproach);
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
            if (kind == RoadEnd.Unfinished)
                Check($"{name}: maior abertura no bloqueio", WidestRoadworkOpening(road, position, outward), m => m < MaxRoadworkOpening, "m");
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
        // Freed right away: hundreds of these left to the garbage collector are reported as leaks when the game closes.
        using var ray = PhysicsRayQueryParameters3D.Create(start, start + reach);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 ? null : hit["collider"].AsGodotObject();
    }
}
