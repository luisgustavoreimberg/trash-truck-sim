using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Camera behind the truck, following its heading but not its roll and pitch. The player can look around the truck. A spring arm brings it closer
/// when the scenery gets between them.
/// </summary>
public partial class ChaseCamera : Node3D
{
    private Truck? _truck;
    private float _heading;
    /// <summary>Where the player looks from, relative to the place behind the truck: X around it, Y upwards. In radians.</summary>
    private Vector2 _orbit;
    private float _sinceLook;
    private SpringArm3D _arm = null!;

    [Export] public DrivingSettings Settings { get; set; } = null!;

    public Camera3D Camera { get; private set; } = null!;

    /// <summary>False while another camera shows the game, as the one in the cab.</summary>
    public bool IsInUse { get; set; } = true;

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
        _orbit = Vector2.Zero;
        Place();
        // The arm only moves the camera on the next physics tick: start it at the end.
        Camera.Position = Vector3.Back * _arm.SpringLength;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_truck is null) return;
        _heading = Mathf.LerpAngle(_heading, HeadingOf(_truck), 1 - Mathf.Exp(-Settings.CameraTurnRate * (float)delta));
        LookAround((float)delta);
        Place();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsInUse && @event is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Right))
            Turn(motion.Relative * Settings.MouseLookSensitivity);
    }

    private void LookAround(float delta)
    {
        _sinceLook += delta;
        var stick = Input.GetVector("look_left", "look_right", "look_up", "look_down");
        if (IsInUse && stick != Vector2.Zero) Turn(stick * Settings.StickLookRate * delta);
        if (Input.IsMouseButtonPressed(MouseButton.Right)) _sinceLook = 0;

        // Parked, the player may be inspecting the truck. On the move, the road matters more.
        if (_sinceLook > Settings.LookReturnDelay && Mathf.Abs(_truck!.ForwardSpeed) > Settings.LookReturnSpeed)
            _orbit *= Mathf.Exp(-Settings.CameraTurnRate * delta);
    }

    /// <summary>Turns the view by an angle in degrees, to the right and down.</summary>
    private void Turn(Vector2 degrees)
    {
        _sinceLook = 0;
        _orbit.X = Mathf.Wrap(_orbit.X - Mathf.DegToRad(degrees.X), -Mathf.Pi, Mathf.Pi);
        _orbit.Y = Mathf.Clamp(_orbit.Y + Mathf.DegToRad(degrees.Y), Mathf.DegToRad(Settings.LookLowestDegrees), Mathf.DegToRad(Settings.LookHighestDegrees));
    }

    private static float HeadingOf(Truck truck) => Mathf.Atan2(truck.GlobalBasis.Z.X, truck.GlobalBasis.Z.Z);

    private void Place()
    {
        var origin = _truck!.GlobalPosition;
        // The arm points from its start to where the camera sits with nothing in the way.
        var reach = new Vector3(0, Settings.CameraHeight - Settings.CameraArmHeight, Settings.CameraDistance);
        _arm.SpringLength = reach.Length();
        _arm.GlobalTransform = new Transform3D(
            new Basis(Vector3.Up, _heading + _orbit.X) * new Basis(Vector3.Right, -Mathf.Atan2(reach.Y, reach.Z) - _orbit.Y),
            origin + Vector3.Up * Settings.CameraArmHeight);

        // A fixed pitch, that of the open view: aiming at the truck would look down at its roof with the arm short.
        var pitch = Mathf.Atan2(Settings.CameraHeight - Settings.CameraTargetHeight, Settings.CameraDistance);
        Camera.Rotation = new Vector3(Mathf.Atan2(reach.Y, reach.Z) - pitch, 0, 0);
    }
}
