using System;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Draws the game's models and saves them as mesh files. Run its scene after changing a model:
/// the game only reads the saved files.
/// </summary>
public partial class ModelBuilder : Node
{
    private static readonly Material White = Paint("f1efe6", 0.35f);
    private static readonly Material Green = Paint("2f8f55", 0.4f);
    private static readonly Material DarkGreen = Paint("226b40", 0.45f);
    private static readonly Material Black = Paint("26282b", 0.7f);
    private static readonly Material Rubber = Paint("1b1b1d", 0.95f);
    private static readonly Material Steel = Paint("a9adb0", 0.35f, metallic: 0.6f);
    private static readonly Material DarkSteel = Paint("4b5055", 0.5f, metallic: 0.4f);
    private static readonly Material Glass = Paint("1f3440", 0.08f, metallic: 0.5f);
    private static readonly Material HeadLight = Paint("fff6d8", 0.2f, glow: 0.6f);
    private static readonly Material Amber = Paint("ff9a1f", 0.3f, glow: 0.5f);
    private static readonly Material Red = Paint("d1261f", 0.3f, glow: 0.35f);
    private static readonly Material Yellow = Paint("f5c02c", 0.5f);
    private static readonly Material Orange = Paint("ff6a13", 0.4f);
    private static readonly Material Wood = Paint("7a5636", 0.9f);
    private static readonly Material Leaf = Paint("5d9b3f", 0.9f);
    private static readonly Material LightLeaf = Paint("79b34d", 0.9f);
    private static readonly Material Pine = Paint("2f6b46", 0.9f);
    private static readonly Material Stone = Paint("bdb8ad", 0.9f);
    private static readonly Material Roof = Paint("b5533c", 0.85f);

    // Turn the cylinders, built upright, to lie across or along the truck.
    private static readonly Basis Across = new(Vector3.Forward, Mathf.Pi / 2);
    private static readonly Basis Along = new(Vector3.Right, Mathf.Pi / 2);

    public override void _Ready()
    {
        Save("Truck/Models/Truck.res", TruckBody());
        Save("Truck/Models/Tailgate.res", Tailgate());
        Save("Truck/Models/Glass.res", TruckGlass());
        Save("Truck/Models/Wheel.res", Wheel());
        Save("Truck/Models/ArmMast.res", ArmMast());
        Save("Truck/Models/ArmBoom.res", ArmBoom());
        Save("Truck/Models/ArmGripper.res", ArmGripper());
        Save("Truck/Models/ArmJaw.res", ArmJaw());
        Save("Truck/Models/CompactorBlade.res", CompactorBlade());
        Save("Track/Models/HouseCream.res", House(Paint("ecd9b0", 0.9f)));
        Save("Track/Models/HouseBlue.res", House(Paint("9cc3cf", 0.9f)));
        Save("Track/Models/HousePink.res", House(Paint("e3a78f", 0.9f)));
        Save("Track/Models/TreeRound.res", RoundTree());
        Save("Track/Models/TreePine.res", PineTree());
        Save("Track/Models/LampPost.res", LampPost());
        Save("Track/Models/Bin.res", Bin());
        Save("Track/Models/BinBody.res", OpenBin());
        Save("Track/Models/BinLid.res", BinLid(new LowPolyMesh(), Vector3.Zero));
        Save("Track/Models/TrashBag.res", TrashBag());
        Save("Track/Models/Fence.res", Fence());
        Save("Village/Models/PowerPlant.res", PowerPlant());
        Save("Village/Models/RoadworkBarrier.res", RoadworkBarrier());

        var roads = GD.Load<PackedScene>("res://Village/Roads.tscn").Instantiate();
        var village = new VillageBuilder([.. roads.GetChildren().Cast<Road>()]);
        SaveSolid("Village/Models/Terrain", village.Terrain(GD.Load<Surface>("res://Track/Surfaces/Grass.tres").Material));
        SaveSolid("Village/Models/Walls", village.Walls(Stone));
        roads.Free();
        GetTree().Quit();
    }

    private static StandardMaterial3D Paint(string color, float roughness, float metallic = 0, float glow = 0) => new()
    {
        AlbedoColor = new Color(color),
        Roughness = roughness,
        Metallic = metallic,
        EmissionEnabled = glow > 0,
        Emission = new Color(color),
        EmissionEnergyMultiplier = glow,
    };

    private static void Save(string path, LowPolyMesh model) => Save(path, model.Build());

    /// <summary>The mesh and a collision shape that follows it exactly.</summary>
    private static void SaveSolid(string path, LowPolyMesh model)
    {
        var mesh = model.Build();
        Save($"{path}.res", mesh);
        Save($"{path}Shape.res", mesh.CreateTrimeshShape());
    }

    private static void Save(string path, Resource resource)
    {
        var error = ResourceSaver.Save(resource, $"res://{path}", ResourceSaver.SaverFlags.Compress);
        if (error != Error.Ok) GD.PushError($"{path}: {error}");
    }

    private static LowPolyMesh TruckBody()
    {
        var m = new LowPolyMesh();
        Chassis(m);
        Cab(m);
        Compactor(m);
        return m;
    }

    private static void Chassis(LowPolyMesh m)
    {
        foreach (var x in new[] { -0.4f, 0.4f }) m.Box(Black, new(x, 0.56f, 0), new(0.1f, 0.16f, 5.2f));
        foreach (var z in new[] { -1.65f, 1.65f })
        {
            m.Cylinder(DarkSteel, new(0, 0.42f, z), 0.07f, 1.5f, 8, turn: Across);
            m.Lathe(DarkSteel, new(0, 0.42f, z), [new(0, -0.17f), new(0.12f, -0.12f), new(0.17f, 0), new(0.12f, 0.12f), new(0, 0.17f)], 8, Across);
        }

        // Tank on one side, battery box and toolbox on the other.
        m.Cylinder(Steel, new(-0.78f, 0.52f, -0.35f), 0.2f, 0.9f, 12, 0.03f, Along);
        foreach (var z in new[] { -0.6f, -0.1f }) m.Cylinder(Black, new(-0.78f, 0.52f, z), 0.21f, 0.04f, 12, 0.005f, Along);
        m.Box(DarkSteel, new(0.78f, 0.5f, -0.55f), new(0.36f, 0.34f, 0.45f));
        m.Box(Black, new(0.78f, 0.5f, 0.2f), new(0.36f, 0.34f, 0.8f));
        m.Box(Steel, new(0.965f, 0.55f, 0.2f), new(0.015f, 0.03f, 0.14f), 0.005f);

        // Rear mudguards: arches over the wheels, with flaps behind.
        foreach (var side in new[] { -1, 1 })
        {
            m.Extrude(Black, Arch(1.65f, 0.4f, 0.5f, 0.54f), 0.34f, 0.01f, side * 0.86f);
            m.Box(Rubber, new(side * 0.86f, 0.36f, 2.21f), new(0.32f, 0.36f, 0.025f), 0.005f);
        }

        m.Box(Black, new(0, 0.42f, 2.62f), new(1.9f, 0.14f, 0.08f));
        for (var i = 0; i < 8; i++) m.Box(i % 2 == 0 ? Yellow : Black, new(-0.8313f + i * 0.2375f, 0.42f, 2.665f), new(0.2375f, 0.12f, 0.012f), 0.002f);
        foreach (var x in new[] { -0.8f, 0.8f }) m.Box(DarkSteel, new(x, 0.5f, 2.72f), new(0.34f, 0.04f, 0.26f), 0.01f);
    }

    private static void Cab(LowPolyMesh m)
    {
        // Lower half, cut out over the wheel.
        var arch = Enumerable.Range(0, 6).Select(i => Mathf.Pi - i * Mathf.Pi / 2 / 5)
            .Select(a => new Vector2(-1.62f + 0.53f * Mathf.Cos(a), 0.42f + 0.53f * Mathf.Sin(a)));
        m.Extrude(White, [new(-2.98f, 0.62f), .. arch.Select(p => p with { Y = Mathf.Max(p.Y, 0.62f) }), new(-1.5f, 0.95f), new(-1.5f, 1.52f), new(-3.02f, 1.52f)], 2, 0.05f);
        m.Extrude(Black, [new(-2.98f, 1.5f), new(-2.98f, 1.6f), new(-2.8f, 1.64f), new(-2.66f, 1.56f), new(-2.66f, 1.5f)], 1.8f, 0.01f);

        // Pillars, back wall and roof around the windows.
        foreach (var x in new[] { -0.94f, 0.94f })
        {
            m.Extrude(White, [new(-3.02f, 1.5f), new(-2.92f, 1.5f), new(-2.72f, 2.26f), new(-2.82f, 2.26f)], 0.1f, 0.02f, x);
            m.Box(White, new(x, 1.88f, -1.62f), new(0.1f, 0.78f, 0.24f));
        }

        m.Box(White, new(0, 1.88f, -1.53f), new(1.9f, 0.78f, 0.06f));
        m.Extrude(White, [new(-2.9f, 2.22f), new(-2.8f, 2.36f), new(-2.55f, 2.42f), new(-1.6f, 2.42f), new(-1.5f, 2.36f), new(-1.5f, 2.22f)], 2, 0.06f);
        m.Box(Black, new(0, 2.26f, -2.95f), new(1.8f, 0.03f, 0.2f), 0.01f);

        // Face: green band, grille, lights and bumper.
        m.Box(Green, new(0, 1.36f, -3.02f), new(1.86f, 0.16f, 0.03f), 0.01f);
        m.Box(Black, new(0, 1.03f, -2.99f), new(1.2f, 0.34f, 0.05f), 0.02f);
        for (var i = 0; i < 4; i++) m.Box(Steel, new(0, 0.91f + i * 0.08f, -3.02f), new(1.12f, 0.025f, 0.03f), 0.008f);
        m.Box(Black, new(0, 0.56f, -2.93f), new(2.04f, 0.3f, 0.32f), 0.06f);
        m.Box(White, new(0, 0.56f, -3.1f), new(0.42f, 0.13f, 0.012f), 0.004f);
        foreach (var side in new[] { -1, 1 })
        {
            m.Box(Black, new(side * 0.79f, 1.03f, -2.99f), new(0.32f, 0.28f, 0.06f), 0.03f);
            m.Cylinder(HeadLight, new(side * 0.77f, 1.03f, -3.02f), 0.1f, 0.04f, 12, 0.015f, Along);
            m.Box(Amber, new(side * 0.92f, 1.03f, -3.0f), new(0.05f, 0.18f, 0.06f), 0.01f);
            m.Cylinder(HeadLight, new(side * 0.72f, 0.56f, -3.09f), 0.06f, 0.02f, 10, 0.006f, Along);

            // Wipers rest on the glass.
            m.Bar(Black, new(side * 0.15f, 1.56f, -3.04f), new(side * 0.15f + 0.42f, 1.72f, -3.0f), 0.012f);

            // Door: seams, handle, stripe and steps.
            var x = side * 1.0f;
            foreach (var z in new[] { -2.72f, -1.7f }) m.Box(Black, new(x, 1.3f, z), new(0.012f, 0.42f, 0.014f), 0.002f);
            m.Box(Black, new(x, 1.09f, -2.21f), new(0.012f, 0.014f, 1.02f), 0.002f);
            m.Box(Black, new(x + side * 0.01f, 1.42f, -1.86f), new(0.03f, 0.035f, 0.16f), 0.008f);
            m.Box(Green, new(x, 1.25f, -2.21f), new(0.014f, 0.1f, 0.98f), 0.003f);
            m.Box(DarkSteel, new(side * 0.93f, 0.5f, -2.42f), new(0.16f, 0.05f, 0.42f), 0.01f);

            // Mirrors on arms ahead of the doors.
            m.Bar(Black, new(side * 0.96f, 2.18f, -2.82f), new(side * 1.17f, 2.12f, -2.95f), 0.014f);
            m.Bar(Black, new(side * 0.98f, 1.62f, -2.95f), new(side * 1.17f, 1.72f, -2.95f), 0.014f);
            m.Box(Black, new(side * 1.18f, 1.92f, -2.95f), new(0.19f, 0.4f, 0.07f), 0.02f);
            m.Box(Steel, new(side * 1.18f, 1.92f, -2.912f), new(0.15f, 0.35f, 0.01f), 0.003f);
        }

        // Steering wheel, on the left.
        var tilt = new Basis(Vector3.Right, 0.5f);
        m.Lathe(Black, new(-0.5f, 1.66f, -2.68f), [new(0.19f, 0), new(0.205f, 0.015f), new(0.22f, 0), new(0.205f, -0.015f), new(0.19f, 0)], 18, tilt);
        m.Bar(Black, new(-0.69f, 1.655f, -2.68f), new(-0.31f, 1.655f, -2.68f), 0.014f);

        // Beacons and horn on the roof.
        foreach (var x in new[] { -0.6f, 0.6f })
        {
            m.Cylinder(Black, new(x, 2.43f, -2.2f), 0.09f, 0.05f, 10);
            m.Lathe(Amber, new(x, 2.45f, -2.2f), [new(0.075f, 0), new(0.07f, 0.08f), new(0.04f, 0.12f), new(0, 0.125f)], 10);
        }
    }

    private static void Compactor(LowPolyMesh m)
    {
        Hopper(m);

        // Box with chamfered edges.
        m.Extrude(Green, [new(-0.36f, 0.68f), new(1.72f, 0.68f), new(1.72f, 2.5f), new(-0.36f, 2.5f)], 2.02f, 0.13f);
        m.Box(DarkGreen, new(0, 0.72f, 0.18f), new(2.08f, 0.12f, 3.1f), 0.02f);
        m.Box(White, new(0, 1.62f, 0.68f), new(2.035f, 0.2f, 1.86f), 0.005f);
        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 1; i < 5; i++) m.Box(DarkGreen, new(side * 1.01f, 1.55f, -0.98f + i * 0.635f), new(0.08f, 1.62f, 0.09f), 0.02f);
            m.Box(DarkGreen, new(side * 0.93f, 2.42f, 0.68f), new(0.1f, 0.1f, 2.08f), 0.03f);
            foreach (var z in new[] { -1.0f, 0.3f, 1.4f }) m.Box(Amber, new(side * 1.045f, 0.72f, z), new(0.02f, 0.05f, 0.1f), 0.005f);
        }

        // The way out, seen with the tailgate open.
        m.Box(Rubber, new(0, 1.55f, 1.725f), new(1.78f, 1.6f, 0.02f), 0.005f);
    }

    /// <summary>The whole rear, in the truck's own space. It swings up to unload.</summary>
    private static LowPolyMesh Tailgate()
    {
        var m = new LowPolyMesh();
        foreach (var side in new[] { -1, 1 })
        {
            // Hopper cheeks: the sides of the mouth where the waste goes in.
            m.Extrude(DarkGreen, [new(1.74f, 0.6f), new(2.3f, 0.52f), new(2.62f, 0.72f), new(2.62f, 1.2f), new(2.46f, 1.36f), new(2.4f, 2.1f), new(2.12f, 2.52f), new(1.74f, 2.52f)], 0.1f, 0.025f, side * 0.97f);
            m.Bar(Steel, new(side * 1.05f, 2.36f, 1.5f), new(side * 1.05f, 1.75f, 2.36f), 0.035f, 8);
            m.Bar(DarkSteel, new(side * 1.05f, 2.36f, 1.5f), new(side * 1.05f, 2.05f, 1.94f), 0.055f, 8);

            // Handrail for the crew and lights.
            m.Bar(Yellow, new(side * 1.05f, 1.0f, 2.56f), new(side * 1.05f, 1.6f, 2.44f), 0.018f);
            m.Box(Black, new(side * 0.97f, 0.96f, 2.63f), new(0.12f, 0.34f, 0.03f), 0.01f);
            m.Box(Red, new(side * 0.97f, 1.04f, 2.65f), new(0.09f, 0.14f, 0.02f), 0.006f);
            m.Box(Amber, new(side * 0.97f, 0.87f, 2.65f), new(0.09f, 0.1f, 0.02f), 0.006f);
        }

        // Between the cheeks: upper cover, blade, dark inside and tub.
        m.Extrude(Green, [new(1.74f, 1.62f), new(2.3f, 1.62f), new(2.37f, 2.08f), new(2.1f, 2.49f), new(1.74f, 2.49f)], 1.86f, 0.02f);
        m.Box(White, new(0, 1.84f, 2.345f), new(1.5f, 0.14f, 0.03f), 0.005f, new Basis(Vector3.Right, 0.15f));
        m.Box(Rubber, new(0, 1.3f, 1.8f), new(1.86f, 0.8f, 0.1f), 0.01f);
        m.Extrude(Steel, [new(1.86f, 1.62f), new(1.96f, 1.62f), new(2.16f, 1.28f), new(2.1f, 1.24f)], 1.84f, 0.01f);
        m.Extrude(DarkSteel, [new(1.8f, 0.62f), new(2.28f, 0.56f), new(2.58f, 0.75f), new(2.58f, 1.12f), new(2.5f, 1.12f), new(2.48f, 0.82f), new(2.25f, 0.68f), new(1.8f, 0.74f)], 1.86f, 0.01f);
        for (var i = 0; i < 8; i++) m.Box(i % 2 == 0 ? Yellow : Black, new(-0.8138f + i * 0.2325f, 1.1f, 2.6f), new(0.2325f, 0.08f, 0.02f), 0.003f);
        m.Cylinder(Amber, new(0, 2.53f, 1.95f), 0.07f, 0.1f, 10, 0.02f);
        return m;
    }

    /// <summary>Open bay behind the cab where the arm empties the bins. Its right side is low, to let them tip in.</summary>
    private static void Hopper(LowPolyMesh m)
    {
        m.Box(Steel, new(0, 0.95f, -0.86f), new(1.9f, 0.1f, 1.02f), 0.01f);
        m.Box(Green, new(0, 1.55f, -1.335f), new(2.02f, 1.74f, 0.05f), 0.01f);
        foreach (var (side, top) in new[] { (-1, 2.5f), (1, 1.75f) })
        {
            m.Box(Green, new(side * 0.97f, (0.68f + top) / 2, -0.86f), new(0.08f, top - 0.68f, 1), 0.01f);
            m.Box(White, new(side * 1.012f, 1.62f, -0.8f), new(0.012f, 0.2f, 0.9f), 0.004f);
            m.Box(DarkGreen, new(side * 0.97f, top - 0.03f, -0.86f), new(0.12f, 0.08f, 1), 0.02f);
        }

        // The way into the closed part of the compactor.
        m.Box(Rubber, new(0, 1.62f, -0.37f), new(1.72f, 1.24f, 0.04f), 0.01f);
        // Rails the arm slides on.
        foreach (var y in new[] { 0.86f, 1.68f }) m.Bar(Steel, new(1.045f, y, -1.4f), new(1.045f, y, -0.32f), 0.025f, 8);
    }

    /// <summary>The arm's parts are in the arm's own space: the ground below the middle of the hopper.</summary>
    private static LowPolyMesh ArmMast()
    {
        var m = new LowPolyMesh();
        foreach (var z in new[] { -0.09f, 0.09f }) m.Box(Yellow, new(1.105f, 1.14f, z), new(0.07f, 1.38f, 0.05f), 0.01f);
        foreach (var y in new[] { 0.48f, 1.8f }) m.Box(DarkSteel, new(1.105f, y, 0), new(0.075f, 0.07f, 0.26f), 0.01f);
        return m;
    }

    /// <summary>1 m long from its origin, along X. The game stretches it.</summary>
    private static LowPolyMesh ArmBoom() => new LowPolyMesh().Box(Steel, new(0.5f, 0, 0), new(1, 0.09f, 0.11f), 0.01f);

    /// <summary>Its origin meets the front of the bin, which lies toward X.</summary>
    private static LowPolyMesh ArmGripper()
    {
        var m = new LowPolyMesh();
        m.Box(Yellow, new(-0.03f, 0, 0), new(0.05f, 0.15f, 0.62f), 0.01f);
        m.Box(DarkSteel, new(-0.045f, 0, 0), new(0.05f, 0.11f, 1.04f), 0.01f);
        return m;
    }

    private static LowPolyMesh ArmJaw()
    {
        var m = new LowPolyMesh();
        m.Box(Yellow, new(0.23f, 0, 0), new(0.52f, 0.1f, 0.035f), 0.008f);
        m.Box(Rubber, new(0.32f, 0, 0), new(0.28f, 0.13f, 0.045f), 0.008f);
        return m;
    }

    /// <summary>Tall enough to show above the roof, so that its movement is seen from behind the truck.</summary>
    private static LowPolyMesh CompactorBlade()
    {
        var m = new LowPolyMesh();
        m.Box(Steel, new(0, 1.76f, 0), new(1.8f, 1.5f, 0.05f), 0.01f);
        foreach (var x in new[] { -0.6f, 0, 0.6f }) m.Box(DarkSteel, new(x, 1.76f, 0), new(0.08f, 1.48f, 0.07f), 0.01f);
        for (var i = 0; i < 8; i++) m.Box(i % 2 == 0 ? Yellow : Black, new(-0.7875f + i * 0.225f, 2.58f, 0), new(0.225f, 0.2f, 0.08f), 0.005f);
        return m;
    }

    private static LowPolyMesh TruckGlass()
    {
        var m = new LowPolyMesh();
        m.Face(Glass, Vector3.Forward, new(-0.92f, 1.52f, -2.99f), new(0.92f, 1.52f, -2.99f), new(0.92f, 2.26f, -2.795f), new(-0.92f, 2.26f, -2.795f));
        foreach (var x in new[] { -0.96f, 0.96f })
            m.Face(Glass, Vector3.Right * x, new(x, 1.5f, -2.95f), new(x, 2.26f, -2.75f), new(x, 2.26f, -1.72f), new(x, 1.5f, -1.72f));
        return m;
    }

    /// <summary>Built around Y, the axis it spins on, and equal on both sides.</summary>
    private static LowPolyMesh Wheel()
    {
        var m = new LowPolyMesh();
        m.Lathe(Rubber, Vector3.Zero, [new(0.25f, -0.13f), new(0.36f, -0.14f), new(0.4f, -0.1f), new(0.4f, -0.02f), new(0.385f, -0.015f), new(0.385f, 0.015f), new(0.4f, 0.02f), new(0.4f, 0.1f), new(0.36f, 0.14f), new(0.25f, 0.13f)], 24);
        foreach (var side in new[] { -1, 1 })
        {
            var turn = side > 0 ? Basis.Identity : new Basis(Vector3.Right, Mathf.Pi);
            m.Lathe(White, Vector3.Zero, [new(0.255f, 0.05f), new(0.255f, 0.13f), new(0.235f, 0.13f), new(0.2f, 0.07f), new(0.11f, 0.09f), new(0, 0.09f)], 16, turn);
            m.Lathe(DarkSteel, Vector3.Zero, [new(0.075f, 0.08f), new(0.07f, 0.14f), new(0.04f, 0.155f), new(0, 0.155f)], 10, turn);
            for (var i = 0; i < 6; i++)
            {
                var around = new Basis(Vector3.Up, i * Mathf.Tau / 6);
                m.Cylinder(Steel, turn * around * new Vector3(0.125f, 0.095f, 0), 0.016f, 0.03f, 6, 0.004f);
                m.Cylinder(Rubber, turn * around.Rotated(Vector3.Up, Mathf.Pi / 6) * new Vector3(0.18f, 0.078f, 0), 0.026f, 0.012f, 8, 0.002f);
            }
        }

        return m;
    }

    private static Vector2[] Arch(float z, float y, float inner, float outer)
    {
        var angles = Enumerable.Range(0, 9).Select(i => Mathf.DegToRad(10 + i * 20)).ToArray();
        Vector2 At(float angle, float radius) => new(z + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle));
        return [.. angles.Select(a => At(a, outer)), .. angles.Reverse().Select(a => At(a, inner))];
    }

    /// <summary>8 m wide and 7 m deep, with the front turned to -Z.</summary>
    private static LowPolyMesh House(Material wall)
    {
        var m = new LowPolyMesh();
        m.Box(Stone, new(0, 0.15f, 0), new(8.2f, 0.3f, 7.2f), 0.04f);
        m.Extrude(wall, [new(-3.5f, 0.3f), new(3.5f, 0.3f), new(3.5f, 3.1f), new(0, 5.2f), new(-3.5f, 3.1f)], 8, 0.03f);
        var slope = Mathf.Atan2(2.1f, 3.5f);
        foreach (var side in new[] { -1, 1 })
        {
            var turn = new Basis(Vector3.Right, side * slope);
            m.Box(Roof, new(0, 4.16f, side * 1.98f), new(8.9f, 0.16f, 4.7f), 0.04f, turn);
            for (var i = 0; i < 6; i++) m.Box(Roof, new Vector3(0, 4.16f, side * 1.98f) + turn * new Vector3(0, 0.09f, -1.95f + i * 0.78f), new(8.92f, 0.05f, 0.1f), 0.015f, turn);
        }

        m.Box(Roof, new(0, 5.36f, 0), new(8.94f, 0.16f, 0.36f), 0.05f);
        m.Box(Roof, new(2.4f, 5.2f, 1.2f), new(0.7f, 1.6f, 0.7f), 0.03f).Box(Stone, new(2.4f, 6.0f, 1.2f), new(0.86f, 0.14f, 0.86f), 0.03f);

        // Door with a step and a porch roof.
        m.Box(White, new(0, 1.4f, -3.52f), new(1.24f, 2.3f, 0.1f)).Box(Wood, new(0, 1.35f, -3.56f), new(1, 2.1f, 0.08f));
        m.Cylinder(Yellow, new(0.36f, 1.35f, -3.62f), 0.04f, 0.05f, 8, turn: Along);
        m.Box(Stone, new(0, 0.12f, -4), new(1.7f, 0.24f, 0.9f), 0.03f);
        m.Box(Roof, new(0, 2.85f, -4), new(2.1f, 0.12f, 1.2f), 0.03f, new Basis(Vector3.Right, -0.25f));
        foreach (var x in new[] { -0.9f, 0.9f }) m.Bar(White, new(x, 0, -4.45f), new(x, 2.7f, -4.45f), 0.05f, 8);

        foreach (var x in new[] { -2.5f, 2.5f })
        {
            m.Box(White, new(x, 1.8f, -3.5f), new(1.5f, 1.3f, 0.12f)).Box(Glass, new(x, 1.8f, -3.55f), new(1.26f, 1.06f, 0.06f));
            m.Box(White, new(x, 1.8f, -3.59f), new(0.06f, 1.06f, 0.04f), 0.01f).Box(White, new(x, 1.8f, -3.59f), new(1.26f, 0.06f, 0.04f), 0.01f);
            foreach (var side in new[] { -1, 1 }) m.Box(DarkGreen, new(x + side * 0.94f, 1.8f, -3.54f), new(0.36f, 1.3f, 0.06f), 0.015f);
            m.Box(Wood, new(x, 1.02f, -3.68f), new(1.4f, 0.22f, 0.26f));
            for (var i = 0; i < 5; i++) m.Lathe(i % 2 == 0 ? Red : LightLeaf, new(x - 0.52f + i * 0.26f, 1.2f, -3.68f), Ball(0.13f), 6);
        }

        foreach (var side in new[] { -1, 1 })
            m.Box(White, new(side * 4, 1.8f, 0), new(0.12f, 1.3f, 1.5f)).Box(Glass, new(side * 4.05f, 1.8f, 0), new(0.06f, 1.06f, 1.26f));
        return m;
    }

    private static Vector2[] Ball(float radius) =>
        [.. Enumerable.Range(0, 5).Select(i => Mathf.Pi * i / 4 - Mathf.Pi / 2).Select(a => new Vector2(Math.Max(0, radius * Mathf.Cos(a)), radius * Mathf.Sin(a)))];

    private static LowPolyMesh RoundTree()
    {
        var m = new LowPolyMesh();
        m.Lathe(Wood, Vector3.Zero, [new(0.32f, 0), new(0.2f, 0.4f), new(0.15f, 2.4f)], 7);
        m.Bar(Wood, new(0, 1.7f, 0), new(0.75f, 2.6f, 0.2f), 0.07f).Bar(Wood, new(0, 1.9f, 0), new(-0.6f, 2.7f, -0.35f), 0.06f);
        m.Lathe(Leaf, new(0, 3.5f, 0), Ball(1.45f), 8, new Basis(Vector3.Right, 0.3f));
        m.Lathe(LightLeaf, new(0.85f, 3.0f, 0.3f), Ball(0.95f), 7, new Basis(Vector3.Forward, 0.5f));
        m.Lathe(Leaf, new(-0.8f, 3.0f, -0.45f), Ball(0.9f), 7, new Basis(Vector3.Right, 0.9f));
        m.Lathe(LightLeaf, new(-0.1f, 4.45f, 0.2f), Ball(0.85f), 7, new Basis(Vector3.Forward, 0.8f));
        return m;
    }

    private static LowPolyMesh PineTree()
    {
        var m = new LowPolyMesh();
        m.Lathe(Wood, Vector3.Zero, [new(0.25f, 0), new(0.16f, 0.3f), new(0.12f, 1.4f)], 7);
        for (var i = 0; i < 4; i++)
        {
            var radius = 1.5f - i * 0.32f;
            m.Lathe(Pine, new(0, 0.9f + i * 0.95f, 0), [new(0, 0.18f), new(radius, 0), new(radius * 0.35f, 0.95f), new(0, 1.5f)], 9, new Basis(Vector3.Up, i * 0.4f));
        }

        return m;
    }

    /// <summary>The arm reaches towards -Z.</summary>
    private static LowPolyMesh LampPost()
    {
        var m = new LowPolyMesh();
        m.Lathe(DarkSteel, Vector3.Zero, [new(0.18f, 0), new(0.18f, 0.25f), new(0.09f, 0.4f), new(0.06f, 5.2f), new(0, 5.25f)], 8);
        m.Bar(DarkSteel, new(0, 5.1f, 0), new(0, 5.5f, -1.4f), 0.045f);
        m.Box(DarkSteel, new(0, 5.5f, -1.6f), new(0.26f, 0.12f, 0.6f), 0.04f).Box(HeadLight, new(0, 5.43f, -1.6f), new(0.18f, 0.03f, 0.46f), 0.01f);
        return m;
    }

    private static LowPolyMesh Bin() => BinLid(BinBody(), BinLidHinge);

    /// <summary>For the bins that are emptied, whose lid is a mesh of its own.</summary>
    private static LowPolyMesh OpenBin() => BinBody().Box(Rubber, new(0, 1, 0), new(0.5f, 0.012f, 0.56f), 0.002f);

    private static readonly Vector3 BinLidHinge = new(0, 1, 0.36f);

    private static LowPolyMesh BinLid(LowPolyMesh m, Vector3 hinge)
    {
        Vector2 At(float z, float y) => new(z + hinge.Z, y + hinge.Y);
        return m.Extrude(Green, [At(-0.72f, 0), At(0, 0), At(0, 0.05f), At(-0.26f, 0.12f), At(-0.72f, 0.06f)], 0.64f, 0.02f);
    }

    private static LowPolyMesh BinBody()
    {
        var m = new LowPolyMesh();
        m.Extrude(DarkGreen, [new(-0.24f, 0.12f), new(0.24f, 0.12f), new(0.32f, 1), new(-0.32f, 1)], 0.58f, 0.03f);
        foreach (var x in new[] { -0.26f, 0.26f }) m.Cylinder(Rubber, new(x, 0.11f, 0.24f), 0.11f, 0.07f, 10, turn: Across);
        m.Bar(Black, new(-0.24f, 1.0f, 0.4f), new(0.24f, 1.0f, 0.4f), 0.02f);
        m.Box(White, new(0, 0.66f, -0.3f), new(0.26f, 0.2f, 0.015f), 0.004f);
        return m;
    }

    private static LowPolyMesh TrashBag()
    {
        var m = new LowPolyMesh();
        m.Lathe(Black, Vector3.Zero, [new(0, 0), new(0.24f, 0.02f), new(0.32f, 0.2f), new(0.24f, 0.4f), new(0.06f, 0.5f), new(0.05f, 0.54f), new(0.12f, 0.64f), new(0, 0.6f)], 8);
        return m;
    }

    /// <summary>4 m long, along X.</summary>
    private static LowPolyMesh Fence()
    {
        var m = new LowPolyMesh();
        foreach (var y in new[] { 0.35f, 0.75f }) m.Box(White, new(0, y, 0.03f), new(4, 0.08f, 0.04f), 0.01f);
        for (var i = 0; i < 16; i++) m.Extrude(White, [new(-0.02f, 0.05f), new(0.01f, 0.05f), new(0.01f, 1.0f), new(-0.02f, 1.0f)], 0.12f, 0.008f, -1.875f + i * 0.25f);
        return m;
    }

    /// <summary>Its door faces the unloading area, marked on the floor of the yard.</summary>
    private static LowPolyMesh PowerPlant()
    {
        var m = new LowPolyMesh();
        m.Box(Stone, new(0, 0.3f, 0), new(24, 0.6f, 12), 0.05f).Box(White, new(0, 5, 0), new(23.6f, 9, 11.6f), 0.1f);
        m.Box(Green, new(0, 9.2f, 0), new(24, 0.9f, 12), 0.1f).Box(DarkSteel, new(0, 9.75f, 0), new(23, 0.3f, 11), 0.05f);
        m.Box(DarkSteel, new(0, 2.8f, -5.85f), new(7, 5.6f, 0.3f), 0.05f);
        for (var i = 0; i < 8; i++) m.Box(Steel, new(0, 0.5f + i * 0.68f, -6.02f), new(6.6f, 0.56f, 0.1f), 0.02f);
        foreach (var x in new[] { -8.5f, 8.5f }) m.Box(Glass, new(x, 6, -5.85f), new(4.5f, 1.4f, 0.2f), 0.03f);
        foreach (var x in new[] { -7f, -3f })
        {
            m.Cylinder(Stone, new(x, 14, 2.5f), 1, 9, 14, 0.05f);
            foreach (var y in new[] { 16f, 17.6f }) m.Cylinder(Red, new(x, y, 2.5f), 1.04f, 0.8f, 14);
        }

        foreach (var x in new[] { -2.5f, 2.5f }) m.Box(Yellow, new(x, 0.01f, -12.1f), new(0.2f, 0.02f, 9.8f), 0.005f);
        foreach (var z in new[] { -17f, -7.2f }) m.Box(Yellow, new(0, 0.01f, z), new(5.2f, 0.02f, 0.2f), 0.005f);
        // Grate over the pit the trucks unload into.
        m.Box(Black, new(0, 0.01f, -8.9f), new(4.6f, 0.02f, 3), 0.005f);
        for (var i = 0; i < 16; i++) m.Box(Steel, new(-2.175f + i * 0.29f, 0.02f, -8.9f), new(0.07f, 0.03f, 3), 0.005f);
        return m;
    }

    /// <summary>
    /// One module of a roadwork barrier, 5.4 m wide, with its origin at the end of the road: the front is -Z, toward the
    /// traffic, and the back is +Z, past the end. Two modules side by side close an avenue of 10 m.
    /// </summary>
    private static LowPolyMesh RoadworkBarrier()
    {
        var m = new LowPolyMesh();
        m.Box(White, new(0, 0.6f, -0.25f), new(5.4f, 1.2f, 0.4f), 0.03f);
        for (var i = 0; i < 9; i += 2) m.Box(Red, new(-2.4f + i * 0.6f, 0.6f, -0.47f), new(0.6f, 1.2f, 0.04f), 0.01f);
        foreach (var x in new[] { -1.8f, 0, 1.8f })
        {
            m.Lathe(Orange, new(x, 0, -1), [new(0.2f, 0), new(0.12f, 0.5f), new(0.03f, 0.62f), new(0, 0.62f)], 10);
            m.Lathe(White, new(x, 0, -1), [new(0.163f, 0.25f), new(0.143f, 0.37f)], 10);
        }

        foreach (var x in new[] { -1.2f, 1.2f }) m.Box(DarkSteel, new(x, 1.35f, -0.15f), new(0.1f, 0.3f, 0.1f), 0.01f);
        m.Box(Yellow, new(0, 1.95f, -0.15f), new(3, 0.9f, 0.1f), 0.02f);
        return m;
    }
}
