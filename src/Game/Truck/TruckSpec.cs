using Godot;

namespace TrashTruck.Game;

/// <summary>Physical parameters of a truck model. Values live in .tres files.</summary>
[GlobalClass]
public partial class TruckSpec : Resource
{
    [Export] public float MassKg { get; set; }

    /// <summary>Relative to the truck origin, which sits on the ground midway between the axles.</summary>
    [Export] public Vector3 CenterOfMass { get; set; }

    [ExportGroup("Payload")]
    [Export] public float PayloadCapacityKg { get; set; }

    /// <summary>Where the payload weighs, relative to the truck origin.</summary>
    [Export] public Vector3 PayloadCenter { get; set; }

    /// <summary>How fast weight comes on and off, in kg/s. All at once would make the truck jump.</summary>
    [Export] public float PayloadChangeRate { get; set; }

    /// <summary>Share of the payload loose enough to swing from side to side.</summary>
    [Export] public float SwingingPayloadFraction { get; set; }

    /// <summary>Share of a sideways push that reaches the loose load.</summary>
    [Export] public float PayloadSwingResponse { get; set; }

    /// <summary>In s, for a full swing to one side, the other and back.</summary>
    [Export] public float PayloadSwingPeriod { get; set; }

    /// <summary>In m/s². Pushes weaker than this do not move the loose load.</summary>
    [Export] public float PayloadSwingFriction { get; set; }

    /// <summary>How far to either side the load can go, in m.</summary>
    [Export] public float PayloadSwingLimit { get; set; }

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
    /// How much proportional grip a loaded tire loses, from 0 (none) to 1 (total grip no longer grows with load).
    /// It weakens the outer tires in a curve, which is what makes a tall truck slide instead of rolling over.
    /// </summary>
    [Export] public float LoadSensitivity { get; set; }

    [ExportGroup("Brakes")]
    /// <summary>Per front wheel at full brake, in N·m.</summary>
    [Export] public float FrontBrakeTorque { get; set; }

    /// <summary>Per rear wheel at full brake, in N·m.</summary>
    [Export] public float RearBrakeTorque { get; set; }

    /// <summary>Of one wheel's brake, in J/K. Kept below a real one, so that a short island descent is enough to overheat it.</summary>
    [Export] public float BrakeHeatCapacity { get; set; }

    /// <summary>Time for a brake to lose about two thirds of its heat, in s.</summary>
    [Export] public float BrakeCoolingTime { get; set; }

    /// <summary>Temperature at which the driver is warned, before any force is lost.</summary>
    [Export] public float BrakeWarningC { get; set; }

    /// <summary>Temperature at which the brake starts to lose force.</summary>
    [Export] public float BrakeFadeStartC { get; set; }

    /// <summary>Temperature at which the brake is at its weakest.</summary>
    [Export] public float BrakeFadeEndC { get; set; }

    /// <summary>Fraction of the force left at the weakest. Enough to hold a full truck on a steep slope.</summary>
    [Export] public float FadedBrakeFraction { get; set; }

    [ExportGroup("Engine")]
    /// <summary>Full throttle torque in N·m (y) by engine speed in rpm (x), in ascending order, up to where the governor starts to act.</summary>
    [Export] public Vector2[] TorqueCurve { get; set; } = [];

    [Export] public float IdleRpm { get; set; }

    /// <summary>The governor takes the torque from the last point of the curve down to zero here.</summary>
    [Export] public float MaxRpm { get; set; }

    /// <summary>Braking torque at the maximum engine speed with the throttle released, in N·m. Fades to zero at idle. Includes the exhaust brake.</summary>
    [Export] public float EngineBrakeTorque { get; set; }

    /// <summary>In kg·m². The wheels carry it along, multiplied by the gear ratio squared.</summary>
    [Export] public float EngineInertia { get; set; }

    /// <summary>How fast the engine changes speed when it is not tied to the wheels, in rpm/s.</summary>
    [Export] public float FreeRevRate { get; set; }

    [ExportGroup("Gearbox")]
    /// <summary>Forward gears from 1st up, without the final drive.</summary>
    [Export] public float[] GearRatios { get; set; } = [];

    [Export] public float ReverseRatio { get; set; }
    [Export] public float FinalDriveRatio { get; set; }

    /// <summary>Fraction of the engine torque that reaches the wheels.</summary>
    [Export] public float DrivetrainEfficiency { get; set; }

    /// <summary>Engine speed the clutch slips at when pulling away at full throttle.</summary>
    [Export] public float LaunchRpm { get; set; }

    /// <summary>Time without drive during a gear change, in s.</summary>
    [Export] public float ShiftTime { get; set; }

    /// <summary>Fastest the truck may still be moving the other way when reverse or 1st engages, in m/s.</summary>
    [Export] public float DirectionChangeSpeed { get; set; }

    [ExportGroup("Automatic shifting")]
    /// <summary>Engine speeds to shift up at, with light (x) and full (y) throttle.</summary>
    [Export] public Vector2 UpshiftRpm { get; set; }

    /// <summary>Engine speeds to shift down at, with light (x) and full (y) throttle.</summary>
    [Export] public Vector2 DownshiftRpm { get; set; }

    /// <summary>Acceleration the next gear must still offer with the current throttle and slope, in m/s². Prevents hunting uphill.</summary>
    [Export] public float MinUpshiftAcceleration { get; set; }

    [ExportGroup("Collision")]
    /// <summary>Running into something faster than this, in m/s along the contact normal, counts as a collision. Scraping the underside never does.</summary>
    [Export] public float CollisionSpeed { get; set; }

    [ExportGroup("Collection")]
    /// <summary>From the middle of the truck to the middle of a bin the arm can pick up, nearest (x) and farthest (y), in m.</summary>
    [Export] public Vector2 ArmReach { get; set; }

    /// <summary>How far ahead of the arm, or behind it, the bin may be, in m.</summary>
    [Export] public float ArmSlide { get; set; }

    /// <summary>Largest angle between the truck and the road the bin stands by.</summary>
    [Export] public float MaxCollectionAngleDegrees { get; set; }

    /// <summary>Slower than this the truck counts as stopped, in m/s.</summary>
    [Export] public float MaxCollectionSpeed { get; set; }

    /// <summary>To pick the bin up and tip it, and the same to put it back, in s.</summary>
    [Export] public float ArmLiftTime { get; set; }

    [Export] public float BinEmptyingTime { get; set; }
    [Export] public float CompactionTime { get; set; }

    /// <summary>How far from the middle of the unloading bay the truck may be, to the sides (X) and along it (Y), in m.</summary>
    [Export] public Vector2 BayTolerance { get; set; }

    /// <summary>Largest angle between the truck and the unloading bay.</summary>
    [Export] public float MaxBayAngleDegrees { get; set; }

    /// <summary>To open the tailgate, and the same to close it, in s.</summary>
    [Export] public float TailgateTime { get; set; }

    [Export] public float UnloadingTime { get; set; }
}
