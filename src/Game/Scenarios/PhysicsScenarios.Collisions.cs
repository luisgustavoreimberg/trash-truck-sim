using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Scenarios of what counts as a collision, and of what a truck does on a normal day without one.</summary>
public partial class PhysicsScenarios
{
    private const float WallSpeed = 4;
    private const float LeaningSpeed = 0.4f;
    private const float LeaningThrottle = 0.3f;
    private const float WallEndsAt = 16;
    private const float BumpySpeed = 8;
    private const float BumpyStart = 16;
    /// <summary>Past the ramp and the bumps of the test track.</summary>
    private const float BumpyEnd = 144;
    private const float BumpyLine = -124;
    private const float BumpyEndsAt = 26;
    private const float DropEndsAt = 5;
    private const string Scraping = "Raspada no fundo";
    private const float ScrapingSpeed = 4;
    private const float ScrapingEndsAt = 10;
    private const string Sliding = "Raspada de lado no muro";
    private const float SlidingSpeed = 8;
    /// <summary>Between the way of the truck and the wall, in degrees. Little of the speed is towards the wall.</summary>
    private const float SlidingAngle = 3;
    private const float SlidingEndsAt = 26;
    /// <summary>Only the truck meant for each of these obstacles looks for things on its layer, so the others pass through.</summary>
    private const uint WedgeLayer = 1 << 1;
    private const uint SlidingWallLayer = 1 << 2;

    private static readonly ServiceTerms TestTerms = new(Value: 1000, Xp: 100, CleanDrivingXp: 50);

    private static readonly string[] WallHits = ["Muro a velocidade moderada vazio", "Muro a velocidade moderada cheio"];
    private static readonly string[] Leanings = ["Encostada no muro vazio", "Encostada no muro cheio"];
    private static readonly string[] BumpyDrives = ["Rampa e ondulações vazio", "Rampa e ondulações cheio"];

    private readonly HashSet<string> _collidedDrives = [];
    private readonly List<string> _drops = [];
    private readonly Dictionary<string, Shift> _shifts = [];

    private void LaunchCollisions()
    {
        foreach (var name in WallHits)
            Launch(name, FacingWall(from: 18.5f), IntoWall, full: IsFull(name), endsAt: WallEndsAt);
        foreach (var name in Leanings)
            Launch(name, FacingWall(from: 1.5f), d => d.Time < SettledAt
                ? new(Brake: 1)
                : new(Mathf.Min(LeaningThrottle, d.ThrottleFor(LeaningSpeed))), full: IsFull(name), endsAt: WallEndsAt);

        var eastwards = new Transform3D(new Basis(Vector3.Up, -Mathf.Pi / 2), new(BumpyStart, 0, BumpyLine));
        foreach (var name in BumpyDrives)
            Launch(name, eastwards, AlongBumps, full: IsFull(name), endsAt: BumpyEndsAt);

        // Launch drops from half a meter, and the game from one.
        foreach (var (where, place) in new[] { ("", Pad("AsphaltPad")), (" no vilarejo", VillageSpot("Start")), (" na ladeira", HillTop) })
            foreach (var full in new[] { false, true })
            {
                var name = $"Queda de 1 m{where} {(full ? "cheio" : "vazio")}";
                _drops.Add(name);
                Launch(name, place.Translated(Vector3.Up * 0.5f), _ => new(Brake: 1), full: full, endsAt: DropEndsAt);
            }

        LaunchScraping();
        LaunchSliding();

        LaunchShiftIntoWall("Colisão no turno", replacedAt: null);
        LaunchShiftIntoWall("Caminhão trocado depois da colisão", replacedAt: WallEndsAt - 2);
        LaunchShiftIntoWall("Caminhão trocado antes da colisão", replacedAt: 2);
    }

    /// <summary>A wedge rising at 30 degrees between the wheels, taller than the underside: only the body meets it.</summary>
    private void LaunchScraping()
    {
        var place = Pad("AsphaltPad");
        var wedge = new StaticBody3D { CollisionLayer = WedgeLayer, Transform = place.TranslatedLocal(new(0, -place.Origin.Y, -10)) };
        var profile = new Vector2[] { new(0, 0), new(1.3f, 0.75f), new(1.8f, 0.75f), new(3.1f, 0) };
        wedge.AddChild(new CollisionShape3D
        {
            Shape = new ConvexPolygonShape3D
            {
                Points = [.. profile.SelectMany(p => new Vector3[] { new(-0.4f, p.Y, -p.X), new(0.4f, p.Y, -p.X) })],
            },
        });
        AddChild(wedge);

        Launch(Scraping, place, d => d.Time < SettledAt ? new(Brake: 1) : new(d.ThrottleFor(ScrapingSpeed)), endsAt: ScrapingEndsAt);
        Drive(Scraping).Truck.CollisionMask |= WedgeLayer;
    }

    /// <summary>A long wall on the right that closes in on the truck, reaching its side 70 m ahead, once it is up to speed.</summary>
    private void LaunchSliding()
    {
        var place = Pad("AsphaltPad");
        var size = new Vector3(1, 5, 80);
        var wall = new StaticBody3D { CollisionLayer = SlidingWallLayer };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new(size.X / 2, 0, 0) });
        wall.Transform = place * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(SlidingAngle)), new(TruckWidth / 2, 0, -70));
        AddChild(wall);

        Launch(Sliding, place, d => d.Time < SettledAt ? new(Brake: 1) : new(d.ThrottleFor(SlidingSpeed)), endsAt: SlidingEndsAt);
        Drive(Sliding).Truck.CollisionMask |= SlidingWallLayer;
    }

    /// <summary>A truck with the given road, in m, between its bumper and the wall of the test track.</summary>
    private Transform3D FacingWall(float from)
    {
        var bumper = TruckScene.Instantiate<Truck>();
        var cab = bumper.GetNode<CollisionShape3D>("CabShape");
        var reach = ((BoxShape3D)cab.Shape).Size.Z / 2 - cab.Position.Z;
        bumper.Free();
        return new Transform3D(new Basis(Vector3.Up, Mathf.Pi), new(0, 0, WallFace - reach - from));
    }

    private float WallFace => GetNode<Node3D>("TestTrack/Wall").Position.Z
        - ((BoxShape3D)GetNode<CollisionShape3D>("TestTrack/Wall/Shape").Shape).Size.Z / 2;

    private static bool IsFull(string name) => name.EndsWith("cheio");

    private static TruckCommands IntoWall(TestDrive drive) =>
        drive.Time < SettledAt ? new(Brake: 1) : new(drive.ThrottleFor(WallSpeed));

    private static TruckCommands AlongBumps(TestDrive drive)
    {
        if (drive.Time < SettledAt) return new(Brake: 1);
        if (drive.Truck.GlobalPosition.X > BumpyEnd) return new(Brake: 0.5f);

        // Heading east, the right of the driver is +Z.
        var off = drive.Truck.GlobalPosition.Z - BumpyLine;
        var drift = -drive.Truck.GlobalBasis.Z.Z;
        return new(drive.ThrottleFor(BumpySpeed), drive.BrakeFor(BumpySpeed), Mathf.Clamp(-0.05f * off - 0.5f * drift, -0.2f, 0.2f));
    }

    private void LaunchShiftIntoWall(string name, float? replacedAt)
    {
        var shift = _shifts[name] = new Shift(new Route([]), CollectingTruck.PayloadCapacityKg, TestTerms);
        var collector = new Collector(shift, [], UnloadingBay);
        var first = replacedAt is null ? name : $"{name}: o antigo";
        Launch(first, FacingWall(from: 18.5f), IntoWall, endsAt: WallEndsAt);
        collector.Use(Drive(first).Truck);
        if (replacedAt is not { } at) return;

        var replaced = false;
        Launch(name, Pad("AsphaltPad"), d =>
        {
            if (!replaced && d.Time >= at)
            {
                replaced = true;
                collector.Use(d.Truck);
            }

            return new(Brake: 1);
        }, endsAt: WallEndsAt);
    }

    private void CheckCollisions()
    {
        void Hit(string name, bool expected) => Check($"{name}: {(expected ? "é colisão" : "não é colisão")}",
            Drive(name).Truck.HardestImpact, _ => _collidedDrives.Contains(name) == expected, "m/s de aproximação");

        foreach (var name in WallHits.Append(BlockedAvenue)) Hit(name, true);
        foreach (var name in TippedDrives) Hit(name, true);

        var reach = WallFace - FacingWall(from: 0).Origin.Z;
        foreach (var name in Leanings)
        {
            // Without this, a truck that never got to the wall would pass.
            Check($"{name}: chega ao muro", WallFace - reach - Drive(name).Samples.Max(s => s.Position.Z), m => m < 0.05f, "m antes dele");
            Hit(name, false);
        }

        foreach (var name in BumpyDrives)
        {
            Check($"{name}: passa por tudo", Drive(name).Samples.Max(s => s.Position.X), x => x > BumpyEnd, "m em X");
            Hit(name, false);
        }

        foreach (var name in VillageLaps.Concat(_drops)) Hit(name, false);

        var scrape = Drive(Scraping).Samples;
        // A truck that missed the wedge would stay level.
        Check($"{Scraping}: sobe na cunha", scrape.Max(s => s.Position.Y) - scrape.First(s => s.Time >= SettledAt).Position.Y, m => m > 0.1f, "m");
        Hit(Scraping, false);

        // Zero would be a truck that never touched the wall.
        Check($"{Sliding}: toca o muro", Drive(Sliding).Truck.HardestImpact, speed => speed > 0.1f, "m/s de aproximação");
        Check($"{Sliding}: chega rápido", Drive(Sliding).Between(SettledAt, SlidingEndsAt).TopSpeed, speed => speed > SlidingSpeed * 0.9f, "m/s");
        Hit(Sliding, false);

        void Recorded(string name, bool expected) => Check($"{name}: {(expected ? "o turno tem colisão" : "o turno não tem colisão")}",
            _shifts[name].HasCollided ? 1 : 0, v => v == (expected ? 1 : 0), "colisão");

        Recorded("Colisão no turno", true);
        Recorded("Caminhão trocado depois da colisão", true);
        Recorded("Caminhão trocado antes da colisão", false);
        // Otherwise the last one proves nothing.
        Hit("Caminhão trocado antes da colisão: o antigo", true);
    }
}
