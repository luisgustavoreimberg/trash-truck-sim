using Godot;

namespace TrashTruck.Game;

/// <summary>One wheel and its suspension. The node sits at the suspension mount.</summary>
public partial class Wheel : RayCast3D
{
    private Node3D _tire = null!;

    public float Compression { get; private set; }
    public float LoadNewtons { get; private set; }

    public override void _Ready() => _tire = GetNode<Node3D>("Tire");

    public void ApplyForces(Truck truck, Vector3 gravity, float delta)
    {
        var spec = truck.Spec;
        TargetPosition = Vector3.Down * (spec.SuspensionLength + spec.WheelRadius);
        ForceRaycastUpdate();

        if (!IsColliding())
        {
            Compression = 0;
            LoadNewtons = 0;
        }
        else
        {
            var contact = GetCollisionPoint();
            var normal = GetCollisionNormal();
            var velocity = truck.VelocityAt(contact);

            Compression = TargetPosition.Length() - GlobalPosition.DistanceTo(contact);
            LoadNewtons = SuspensionForce(spec, closingSpeed: -velocity.Dot(normal));

            var force = normal * LoadNewtons + ParkingForce(spec, velocity, normal, gravity, delta);
            truck.ApplyForce(force, contact - truck.GlobalPosition);
        }

        _tire.Position = Vector3.Down * (spec.SuspensionLength - Compression);
    }

    private float SuspensionForce(TruckSpec spec, float closingSpeed)
    {
        var spring = Compression * spec.SpringStiffness;
        var bumpStop = Mathf.Max(0, Compression - spec.BumpStopCompression) * spec.BumpStopStiffness;
        var damper = closingSpeed * spec.DamperStrength;
        // The ground can only push the wheel, never pull it.
        return Mathf.Max(0, spring + bumpStop + damper);
    }

    /// <summary>
    /// Keeps a truck without tires from sliding: cancels gravity along the slope and damps the rest,
    /// up to the available grip. T03 replaces this with the tire model.
    /// </summary>
    private Vector3 ParkingForce(TruckSpec spec, Vector3 velocity, Vector3 normal, Vector3 gravity, float delta)
    {
        const float velocityCorrectionPerStep = 0.2f;

        var supportedMass = LoadNewtons / Mathf.Max(0.1f, -gravity.Dot(normal));
        var stop = -velocity.Slide(normal) * velocityCorrectionPerStep / delta;
        return (supportedMass * (stop - gravity.Slide(normal))).LimitLength(LoadNewtons * spec.ParkingGrip);
    }
}
