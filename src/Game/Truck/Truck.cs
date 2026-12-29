using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

public partial class Truck : RigidBody3D
{
    [Export] public TruckSpec Spec { get; set; } = null!;

    public IReadOnlyList<Wheel> Wheels { get; private set; } = [];

    /// <summary>Stay in effect until replaced. Players and tests drive only through here.</summary>
    public TruckCommands Commands { get; set; }

    /// <summary>In m/s, negative when moving backwards.</summary>
    public float ForwardSpeed => -LinearVelocity.Dot(GlobalBasis.Z);

    public override void _Ready()
    {
        Mass = Spec.MassKg;
        CenterOfMassMode = CenterOfMassModeEnum.Custom;
        CenterOfMass = Spec.CenterOfMass;
        Wheels = GetChildren().OfType<Wheel>().ToList();
    }

    public override void _PhysicsProcess(double delta)
    {
        var steerAngle = Mathf.Clamp(Commands.Steering, -1, 1) * Mathf.DegToRad(Spec.MaxSteerAngleDegrees);
        var throttle = Mathf.Clamp(Commands.Throttle, 0, 1);
        var brake = Mathf.Clamp(Commands.Brake, 0, 1);

        foreach (var wheel in Wheels)
        {
            var brakeTorque = brake * (wheel.Steers ? Spec.FrontBrakeTorque : Spec.RearBrakeTorque);
            wheel.ApplyForces(
                this,
                wheel.Steers ? steerAngle : 0,
                wheel.Drives ? throttle * DriveTorque(wheel) : 0,
                brakeTorque,
                (float)delta);
        }
    }

    public Vector3 VelocityAt(Vector3 globalPoint) =>
        LinearVelocity + AngularVelocity.Cross(globalPoint - ToGlobal(CenterOfMass));

    /// <summary>Provisional: constant torque limited by power. T04 replaces it with engine and gearbox.</summary>
    private float DriveTorque(Wheel wheel) =>
        Mathf.Min(Spec.WheelDriveTorque, Spec.WheelDrivePower / Mathf.Max(1, Mathf.Abs(wheel.AngularVelocity)));
}
