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

    [ExportGroup("Wheels")]
    /// <summary>Of one wheel with its tire and brake, in kg·m².</summary>
    [Export] public float WheelInertia { get; set; }

    [Export] public float MaxSteerAngleDegrees { get; set; }

    [ExportGroup("Tires")]
    /// <summary>Force per unit of load and of slip ratio, for small slips.</summary>
    [Export] public float LongitudinalStiffness { get; set; }

    /// <summary>Force per unit of load and of slip angle tangent, for small slips.</summary>
    [Export] public float CorneringStiffness { get; set; }

    /// <summary>Distance rolled until the tire builds most of its force, in m.</summary>
    [Export] public float RelaxationLength { get; set; }

    /// <summary>Damping of the tread spring, in s. Keeps a parked truck from rocking on its tires.</summary>
    [Export] public float TreadDampingTime { get; set; }

    /// <summary>Grip left when sliding fast, as a fraction of the peak.</summary>
    [Export] public float SlidingGripRatio { get; set; }

    /// <summary>Sliding speed at which half of that loss has happened, in m/s.</summary>
    [Export] public float SlidingGripSpeed { get; set; }

    /// <summary>Load at which the tire has exactly the grip of the surface, in N.</summary>
    [Export] public float NominalTireLoad { get; set; }

    /// <summary>
    /// Fraction of grip lost each time the load grows by one nominal load. It wears down the outer tires in a
    /// curve, which is what makes a tall truck slide instead of rolling over.
    /// </summary>
    [Export] public float LoadSensitivity { get; set; }

    [ExportGroup("Brakes")]
    /// <summary>Per front wheel at full brake, in N·m.</summary>
    [Export] public float FrontBrakeTorque { get; set; }

    /// <summary>Per rear wheel at full brake, in N·m.</summary>
    [Export] public float RearBrakeTorque { get; set; }

    [ExportGroup("Provisional drive")]
    /// <summary>Per driven wheel at full throttle, in N·m. Provisional until T04.</summary>
    [Export] public float WheelDriveTorque { get; set; }

    /// <summary>Per driven wheel, in W. Limits the torque at speed. Provisional until T04.</summary>
    [Export] public float WheelDrivePower { get; set; }
}
