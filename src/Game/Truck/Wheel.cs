using Godot;

namespace TrashTruck.Game;

/// <summary>One wheel with its suspension and tire. The node sits at the suspension mount.</summary>
public partial class Wheel : RayCast3D
{
    /// <summary>Wheel and tread are much stiffer than the chassis, so they advance in smaller steps.</summary>
    private const int Substeps = 16;

    [Export] public bool Steers { get; set; }
    [Export] public bool Drives { get; set; }

    private readonly Tire _tire = new();
    private Node3D _tireMesh = null!;
    private Basis _tireMeshRest;
    private float _rollAngle;

    public Brake Brake { get; } = new();
    public float Compression { get; private set; }
    public float LoadNewtons { get; private set; }

    /// <summary>In rad/s, positive when rolling forward.</summary>
    public float AngularVelocity { get; private set; }

    /// <summary>What the wheel stands on. Null in the air or on ground that declares no surface.</summary>
    public Surface? Surface { get; private set; }

    public override void _Ready()
    {
        _tireMesh = GetNode<Node3D>("Tire");
        _tireMeshRest = _tireMesh.Basis;
    }

    /// <param name="steerAngle">In radians, positive to the right.</param>
    /// <param name="brakeTorque">In N·m, never negative. Opposes whichever way the wheel turns.</param>
    public void ApplyForces(Truck truck, float steerAngle, WheelDrive drive, float brakeTorque, float delta)
    {
        var spec = truck.Spec;
        TargetPosition = Vector3.Down * (spec.SuspensionLength + spec.WheelRadius);
        ForceRaycastUpdate();
        Brake.Cool(spec, delta);
        brakeTorque *= Brake.Strength(spec);

        if (!IsColliding())
        {
            Compression = 0;
            LoadNewtons = 0;
            Surface = null;
            _tire.Release();
            Spin(spec, drive, brakeTorque, rollingTorque: 0, delta);
        }
        else
        {
            var contact = GetCollisionPoint();
            var normal = GetCollisionNormal();
            var velocity = truck.VelocityAt(contact);

            Compression = TargetPosition.Length() - GlobalPosition.DistanceTo(contact);
            LoadNewtons = SuspensionForce(spec, closingSpeed: -velocity.Dot(normal));
            Surface = Surface.Of(GetCollider());

            var heading = -truck.GlobalBasis.Z.Rotated(truck.GlobalBasis.Y, -steerAngle);
            var forward = heading.Slide(normal).Normalized();
            var right = forward.Cross(normal);
            var groundVelocity = new Vector2(velocity.Dot(right), velocity.Dot(forward));

            var tireForce = RollOnGround(spec, groundVelocity, drive, brakeTorque, delta);
            var force = normal * LoadNewtons + right * tireForce.X + forward * tireForce.Y;
            truck.ApplyForce(force, contact - truck.GlobalPosition);
        }

        _rollAngle = Mathf.Wrap(_rollAngle + AngularVelocity * delta, 0, Mathf.Tau);
        _tireMesh.Position = Vector3.Down * (spec.SuspensionLength - Compression);
        _tireMesh.Basis = new Basis(Vector3.Up, -steerAngle) * new Basis(Vector3.Right, -_rollAngle) * _tireMeshRest;
    }

    /// <summary>Turns the wheel against the ground and returns the average tire force, as (right, forward).</summary>
    private Vector2 RollOnGround(TruckSpec spec, Vector2 groundVelocity, WheelDrive drive, float brakeTorque, float delta)
    {
        var step = delta / Substeps;
        var rollingTorque = (Surface?.RollingResistance ?? 0) * LoadNewtons * spec.WheelRadius;
        var total = Vector2.Zero;
        for (var i = 0; i < Substeps; i++)
        {
            var treadVelocity = AngularVelocity * spec.WheelRadius;
            var slip = new Vector2(0, treadVelocity) - groundVelocity;
            var force = _tire.Step(spec, Surface?.Grip ?? 0, LoadNewtons, slip, Mathf.Abs(treadVelocity), step);
            Spin(spec, drive with { Torque = drive.Torque - force.Y * spec.WheelRadius }, brakeTorque, rollingTorque, step);
            total += force;
        }
        return total / Substeps;
    }

    private void Spin(TruckSpec spec, WheelDrive drive, float brakeTorque, float rollingTorque, float delta)
    {
        var inertia = spec.WheelInertia + drive.Inertia;
        var free = AngularVelocity + drive.Torque / inertia * delta;
        // Resistance can stop the wheel, never turn it backwards. A stopped wheel stays exactly stopped.
        var resistingTorque = brakeTorque + rollingTorque;
        var slowed = Mathf.MoveToward(free, 0, resistingTorque / inertia * delta);
        if (brakeTorque > 0)
        {
            var energyLost = inertia * (free * free - slowed * slowed) / 2;
            Brake.Absorb(spec, energyLost * brakeTorque / resistingTorque);
        }
        AngularVelocity = slowed;
    }

    private float SuspensionForce(TruckSpec spec, float closingSpeed)
    {
        var spring = Compression * spec.SpringStiffness;
        var bumpStop = Mathf.Max(0, Compression - spec.BumpStopCompression) * spec.BumpStopStiffness;
        var damper = closingSpeed * spec.DamperStrength;
        // The ground can only push the wheel, never pull it.
        return Mathf.Max(0, spring + bumpStop + damper);
    }
}
