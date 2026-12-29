using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Camera behind the truck, following its heading but not its roll and pitch. A spring arm brings it closer
/// when the scenery gets between them.
/// </summary>
public partial class ChaseCamera : Node3D
{
    private Truck? _truck;
    private float _heading;
    private SpringArm3D _arm = null!;

    [Export] public DrivingSettings Settings { get; set; } = null!;

    public Camera3D Camera { get; private set; } = null!;

    public override void _Ready()
    {
        _arm = GetNode<SpringArm3D>("Arm");
        Camera = GetNode<Camera3D>("Arm/Camera");
    }

    /// <summary>Jumps straight behind the given truck.</summary>
    public void Follow(Truck truck)
    {
        _truck = truck;
        _arm.ClearExcludedObjects();
        _arm.AddExcludedObject(truck.GetRid());
        _heading = HeadingOf(truck);
        Place();
        // The arm only moves the camera on the next physics tick: start it at the end.
        Camera.Position = Vector3.Back * _arm.SpringLength;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_truck is null) return;
        _heading = Mathf.LerpAngle(_heading, HeadingOf(_truck), 1 - Mathf.Exp(-Settings.CameraTurnRate * (float)delta));
        Place();
    }

    private static float HeadingOf(Truck truck) => Mathf.Atan2(truck.GlobalBasis.Z.X, truck.GlobalBasis.Z.Z);

    private void Place()
    {
        var origin = _truck!.GlobalPosition;
        // The arm points from its start to where the camera sits with nothing in the way.
        var reach = new Vector3(0, Settings.CameraHeight - Settings.CameraArmHeight, Settings.CameraDistance);
        _arm.SpringLength = reach.Length();
        _arm.GlobalTransform = new Transform3D(
            new Basis(Vector3.Up, _heading) * new Basis(Vector3.Right, -Mathf.Atan2(reach.Y, reach.Z)),
            origin + Vector3.Up * Settings.CameraArmHeight);

        // A fixed pitch, that of the open view: aiming at the truck would look down at its roof with the arm short.
        var pitch = Mathf.Atan2(Settings.CameraHeight - Settings.CameraTargetHeight, Settings.CameraDistance);
        Camera.Rotation = new Vector3(Mathf.Atan2(reach.Y, reach.Z) - pitch, 0, 0);
    }
}
