using Godot;

namespace TrashTruck.Game;

/// <summary>Physical parameters of a truck model. Values live in .tres files.</summary>
[GlobalClass]
public partial class TruckSpec : Resource
{
    [Export] public float MassKg { get; set; }

    /// <summary>Relative to the truck origin, which sits on the ground midway between the axles.</summary>
    [Export] public Vector3 CenterOfMass { get; set; }

    [ExportGroup("Suspension")]
    [Export] public float WheelRadius { get; set; }

    /// <summary>Distance from the mount to the wheel hub with the wheel hanging free.</summary>
    [Export] public float SuspensionLength { get; set; }

    [Export] public float SpringStiffness { get; set; }
    [Export] public float DamperStrength { get; set; }

    /// <summary>Compression at which the bump stop starts to act.</summary>
    [Export] public float BumpStopCompression { get; set; }

    [Export] public float BumpStopStiffness { get; set; }

    [ExportGroup("Parking hold")]
    [Export] public float ParkingGrip { get; set; }

    /// <summary>How fast remaining sliding speed is removed, in 1/s.</summary>
    [Export] public float ParkingDampingRate { get; set; }
}
