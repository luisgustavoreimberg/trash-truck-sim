using Godot;

namespace TrashTruck.Game;

/// <summary>
/// The part of the payload that swings from side to side like a pendulum. The suspension settles within one change of
/// direction, but the load is barely damped. A single curve moves it little; turns repeated in its rhythm make it swing
/// wider each time, until it takes the truck with it.
/// </summary>
public sealed class PayloadSwing
{
    private Vector3 _lastVelocity;
    private float _speed;

    /// <summary>How far to the right of its resting place the load is, in m.</summary>
    public float Offset { get; private set; }

    /// <summary>Advances the swing and returns the torque of the weight that is out of place, in N·m.</summary>
    public Vector3 Step(Truck truck, float payloadKg, float delta)
    {
        var spec = truck.Spec;
        var gravity = truck.GetGravity();
        var side = truck.GlobalBasis.X;
        // What the load feels pushes it out of a curve, and down the slope on a tilted body.
        var push = (gravity - (truck.LinearVelocity - _lastVelocity) / delta).Dot(side);
        _lastVelocity = truck.LinearVelocity;

        var frequency = Mathf.Tau / spec.PayloadSwingPeriod;
        _speed += (push * spec.PayloadSwingResponse - frequency * frequency * Offset - 2 * spec.PayloadSwingDamping * frequency * _speed) * delta;
        Offset += _speed * delta;
        if (Mathf.Abs(Offset) > spec.PayloadSwingLimit)
        {
            // Against the wall of the body.
            Offset = Mathf.Clamp(Offset, -spec.PayloadSwingLimit, spec.PayloadSwingLimit);
            _speed = 0;
        }

        return (side * Offset).Cross(gravity * payloadKg * spec.SwingingPayloadFraction);
    }
}
