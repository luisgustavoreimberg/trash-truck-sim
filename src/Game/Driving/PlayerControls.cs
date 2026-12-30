using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Turns the keyboard and the controller into truck commands. Both are always read and the stronger one wins,
/// so changing from one to the other needs no setting. A new instance starts with everything released.
/// </summary>
public sealed class PlayerControls(DrivingSettings settings)
{
    // How far the keys have pressed each control. The controller is analog already and needs none of this.
    private float _throttle;
    private float _brake;
    private float _steering;

    private bool _reverse;
    private int? _manualGear;

    /// <summary>Call once every physics tick.</summary>
    /// <param name="truck">Only read, for the gear it is in.</param>
    public TruckCommands Next(Truck truck, float delta)
    {
        ReadGearbox(truck);

        _throttle = Press(_throttle, Input.GetActionStrength("throttle_key"),
            settings.ThrottlePressRate, settings.ThrottleReleaseRate, delta);
        _brake = Press(_brake, Input.GetActionStrength("brake_key"),
            settings.BrakePressRate, settings.BrakeReleaseRate, delta);
        _steering = Mathf.MoveToward(_steering, Input.GetAxis("steer_left_key", "steer_right_key"),
            settings.SteeringRate * delta);
        var stick = Input.GetAxis("steer_left_pad", "steer_right_pad");

        return new(
            Throttle: Mathf.Max(_throttle, Input.GetActionStrength("throttle_pad")),
            Brake: Mathf.Max(_brake, Input.GetActionStrength("brake_pad")),
            Steering: Mathf.Abs(stick) > Mathf.Abs(_steering) ? stick : _steering,
            Reverse: _reverse,
            ManualGear: _manualGear,
            Arm: Input.IsActionPressed("arm"),
            Compactor: Input.IsActionPressed("compactor"));
    }

    private static float Press(float current, float target, float pressRate, float releaseRate, float delta) =>
        Mathf.MoveToward(current, target, (target > current ? pressRate : releaseRate) * delta);

    private void ReadGearbox(Truck truck)
    {
        if (Input.IsActionJustPressed("toggle_reverse")) _reverse = !_reverse;
        if (Input.IsActionJustPressed("toggle_manual"))
            _manualGear = _manualGear is null ? Mathf.Max(1, truck.Powertrain.Gear) : null;
        if (Input.IsActionJustPressed("gear_up") && _manualGear < truck.Spec.GearRatios.Length) _manualGear++;
        if (Input.IsActionJustPressed("gear_down") && _manualGear > 1) _manualGear--;
    }
}
