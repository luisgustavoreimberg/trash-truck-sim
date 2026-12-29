using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

public partial class Truck : RigidBody3D
{
    [Export] public TruckSpec Spec { get; set; } = null!;

    public IReadOnlyList<Wheel> Wheels { get; private set; } = [];

    public override void _Ready()
    {
        Mass = Spec.MassKg;
        CenterOfMassMode = CenterOfMassModeEnum.Custom;
        CenterOfMass = Spec.CenterOfMass;
        Wheels = GetChildren().OfType<Wheel>().ToList();
    }

    public override void _PhysicsProcess(double delta)
    {
        var gravity = GetGravity();
        foreach (var wheel in Wheels) wheel.ApplyForces(this, gravity, (float)delta);
    }

    public Vector3 VelocityAt(Vector3 globalPoint) =>
        LinearVelocity + AngularVelocity.Cross(globalPoint - ToGlobal(CenterOfMass));
}
