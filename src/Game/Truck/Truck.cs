using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

public partial class Truck : RigidBody3D
{
    private readonly PayloadSwing _payloadSwing = new();
    private float _carriedKg;

    [Export] public TruckSpec Spec { get; set; } = null!;

    public IReadOnlyList<Wheel> Wheels { get; private set; } = [];
    public Powertrain Powertrain { get; private set; } = null!;

    /// <summary>Stay in effect until replaced. Players and tests drive only through here.</summary>
    public TruckCommands Commands { get; set; }

    /// <summary>Weight the truck is to carry, up to its capacity. It comes on, or off, over a moment.</summary>
    public float PayloadKg { get; set; }

    private float TargetPayloadKg => Mathf.Clamp(PayloadKg, 0, Spec.PayloadCapacityKg);

    /// <summary>In m/s, negative when moving backwards.</summary>
    public float ForwardSpeed => -LinearVelocity.Dot(GlobalBasis.Z);

    public override void _Ready()
    {
        CenterOfMassMode = CenterOfMassModeEnum.Custom;
        Carry(TargetPayloadKg);
        Wheels = GetChildren().OfType<Wheel>().ToList();
        Powertrain = new Powertrain(this);
    }

    public override void _PhysicsProcess(double delta)
    {
        var steerAngle = Mathf.Clamp(Commands.Steering, -1, 1) * Mathf.DegToRad(Spec.MaxSteerAngleDegrees);
        var brake = Mathf.Clamp(Commands.Brake, 0, 1);
        var drive = Powertrain.Step((float)delta);

        if (_carriedKg != TargetPayloadKg)
            Carry(Mathf.MoveToward(_carriedKg, TargetPayloadKg, Spec.PayloadChangeRate * (float)delta));

        ApplyTorque(_payloadSwing.Step(this, _carriedKg, (float)delta));

        foreach (var wheel in Wheels)
        {
            var brakeTorque = brake * (wheel.Steers ? Spec.FrontBrakeTorque : Spec.RearBrakeTorque);
            wheel.ApplyForces(
                this,
                wheel.Steers ? steerAngle : 0,
                wheel.Drives ? drive : default,
                brakeTorque,
                (float)delta);
        }
    }

    private void Carry(float payloadKg)
    {
        _carriedKg = payloadKg;
        Mass = Spec.MassKg + payloadKg;
        CenterOfMass = (Spec.CenterOfMass * Spec.MassKg + Spec.PayloadCenter * payloadKg) / Mass;
    }

    public Vector3 VelocityAt(Vector3 globalPoint) =>
        LinearVelocity + AngularVelocity.Cross(globalPoint - ToGlobal(CenterOfMass));
}
