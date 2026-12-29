using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Brush tire with memory. The tread is a spring between rim and ground: slip stretches it, rolling renews
/// it, and grip limits how far it stretches. A rolling tire therefore follows the usual slip curve, while a
/// stopped and braked one holds like a spring, with no special case and no division by speed.
/// All vectors here are (right, forward) in the contact plane.
/// </summary>
public sealed class Tire
{
    private Vector2 _stretch;

    public void Release() => _stretch = Vector2.Zero;

    /// <summary>Advances the tread and returns the force of the ground on the tire, in newtons.</summary>
    /// <param name="slip">Velocity of the ground relative to the tread, in m/s. It is what stretches the tread.</param>
    /// <param name="treadSpeed">How fast the tread passes through the contact patch, in m/s.</param>
    public Vector2 Step(TruckSpec spec, float grip, float load, Vector2 slip, float treadSpeed, float delta)
    {
        if (grip <= 0 || load <= 0)
        {
            Release();
            return Vector2.Zero;
        }

        var peakGrip = grip * LoadFactor(spec, load);
        var stiffness = new Vector2(spec.CorneringStiffness, spec.LongitudinalStiffness) / spec.RelaxationLength;

        // Implicit in the renewal term, so it stays stable at any speed.
        var stretched = (_stretch + slip * delta) / (1 + treadSpeed * delta / spec.RelaxationLength);

        // One limit for both directions: whatever braking or traction uses is not left for cornering.
        var excess = Mathf.Max(1, (stretched * stiffness).Length() / (FullSlideDemand * peakGrip));
        var held = stretched / excess;
        var slidingSpeed = (stretched - held).Length() / delta;
        var stretchRate = (held - _stretch) / delta;
        _stretch = held;

        var slidingGrip = peakGrip * spec.SlidingGripRatio;
        var currentGrip = slidingGrip + (peakGrip - slidingGrip) / (1 + slidingSpeed / spec.SlidingGripSpeed);

        // Rolling already renews the tread faster than it could rock, so the damping fades with speed.
        var dampingTime = spec.TreadDampingTime / (1 + treadSpeed * spec.TreadDampingTime / spec.RelaxationLength);
        var demand = (held + stretchRate * dampingTime) * stiffness;
        return demand.Normalized() * currentGrip * load * GripShare(demand.Length() / peakGrip);
    }

    /// <summary>Normalized demand at which the whole contact patch slides.</summary>
    private const float FullSlideDemand = 3;

    /// <summary>Brush model curve: starts linear with slope 1 and flattens at 1 when the whole patch slides.</summary>
    private static float GripShare(float demand)
    {
        var x = Mathf.Min(demand, FullSlideDemand);
        return x - x * x / 3 + x * x * x / 27;
    }

    /// <summary>A heavily loaded tire grips proportionally less, though never less in total.</summary>
    private static float LoadFactor(TruckSpec spec, float load) =>
        Mathf.Min(1.2f, Mathf.Pow(load / spec.NominalTireLoad, -spec.LoadSensitivity));
}
