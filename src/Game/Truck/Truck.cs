using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

public partial class Truck : RigidBody3D
{
    /// <summary>Cosine of the widest angle from the truck's up at which a contact still counts as underside: 45°.</summary>
    private const float UndersideAlignment = 0.707f;

    private readonly PayloadSwing _payloadSwing = new();
    private float _carriedKg;
    // The state of a tick with a contact already has the blow taken out of its velocity.
    private Vector3 _velocityBefore;
    private Vector3 _spinBefore;

    [Export] public TruckSpec Spec { get; set; } = null!;

    public IReadOnlyList<Wheel> Wheels { get; private set; } = [];
    public Powertrain Powertrain { get; private set; } = null!;
    public SideArm Arm { get; private set; } = null!;
    public Compactor Compactor { get; private set; } = null!;
    public Tailgate Tailgate { get; private set; } = null!;

    /// <summary>Set while the arm or the tailgate works, to hold the truck in place.</summary>
    public bool IsHeld { get; set; }

    /// <summary>Stay in effect until replaced. Players and tests drive only through here.</summary>
    public TruckCommands Commands { get; set; }

    /// <summary>What the truck does about them: while held it stays braked, whatever the driver asks.</summary>
    public TruckCommands ObeyedCommands => IsHeld ? Commands with { Throttle = 0, Brake = 1 } : Commands;

    /// <summary>Weight the truck is to carry, up to its capacity. It comes on, or off, over a moment.</summary>
    public float PayloadKg { get; set; }

    private float TargetPayloadKg => Mathf.Clamp(PayloadKg, 0, Spec.PayloadCapacityKg);

    /// <summary>Raised when the truck runs into something hard enough to count.</summary>
    public event Action? Collided;

    /// <summary>Fastest the truck has run into anything, its underside aside, in m/s. For the scenarios to measure.</summary>
    public float HardestImpact { get; private set; }

    /// <summary>In m/s, negative when moving backwards.</summary>
    public float ForwardSpeed => -LinearVelocity.Dot(GlobalBasis.Z);

    public override void _Ready()
    {
        CenterOfMassMode = CenterOfMassModeEnum.Custom;
        Carry(TargetPayloadKg);
        Wheels = GetChildren().OfType<Wheel>().ToList();
        Powertrain = new Powertrain(this);
        Arm = GetNode<SideArm>("Arm");
        Compactor = GetNode<Compactor>("Compactor");
        Tailgate = GetNode<Tailgate>("Tailgate");
    }

    public override void _PhysicsProcess(double delta)
    {
        var steerAngle = Mathf.Clamp(ObeyedCommands.Steering, -1, 1) * Mathf.DegToRad(Spec.MaxSteerAngleDegrees);
        var brake = Mathf.Clamp(ObeyedCommands.Brake, 0, 1);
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

    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        for (var i = 0; i < state.GetContactCount(); i++)
        {
            // From what was touched towards the truck, in the world. Along the truck's own up, it is the underside scraping.
            var normal = state.GetContactLocalNormal(i);
            if (normal.Dot(state.Transform.Basis.Y) > UndersideAlignment) continue;

            var arm = state.GetContactLocalPosition(i) - state.Transform * CenterOfMass;
            var approach = -(_velocityBefore + _spinBefore.Cross(arm)).Dot(normal);
            HardestImpact = Mathf.Max(HardestImpact, approach);
            if (approach > Spec.CollisionSpeed) Collided?.Invoke();
        }

        _velocityBefore = state.LinearVelocity;
        _spinBefore = state.AngularVelocity;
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
