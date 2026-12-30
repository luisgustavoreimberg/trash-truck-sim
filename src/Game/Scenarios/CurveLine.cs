using Godot;

namespace TrashTruck.Game;

/// <summary>Center line of the test track's straight, 90 degree curve and exit, and a driver that follows it.</summary>
public static class CurveLine
{
    private const float Radius = 24;
    private const float Length = Radius * Mathf.Pi / 2;
    private const float LookAhead = 7;
    private static readonly Vector2 Start = new(0, -100);

    /// <summary>Distance along the line, zero where the curve begins.</summary>
    public static float ProgressAt(Vector3 position)
    {
        var p = Recording.Flat(position) - Start;
        if (p.Y > 0) return -p.Y;
        return p.X < Radius ? Mathf.Atan2(-p.Y, Radius - p.X) * Radius : Length + p.X - Radius;
    }

    public static bool IsInCurve(Vector3 position) => ProgressAt(position) is > 5 and < Length;

    public static float DistanceFromCenter(Vector3 position) =>
        Recording.Flat(position).DistanceTo(CenterAt(ProgressAt(position)));

    /// <summary>Steering command that heads for a point on the line some meters ahead.</summary>
    public static float SteeringFor(Truck truck)
    {
        var target = CenterAt(ProgressAt(truck.GlobalPosition) + LookAhead);
        return SteeringToward(truck, target);
    }

    /// <summary>Steering command of the arc that takes the truck to a point seen from above.</summary>
    public static float SteeringToward(Truck truck, Vector2 target)
    {
        var local = truck.ToLocal(new Vector3(target.X, truck.GlobalPosition.Y, target.Y));
        var curvature = 2 * local.X / local.LengthSquared();
        var wheelbase = truck.Wheels[^1].Position.Z - truck.Wheels[0].Position.Z;
        return Mathf.Clamp(Mathf.Atan(curvature * wheelbase) / Mathf.DegToRad(truck.Spec.MaxSteerAngleDegrees), -1, 1);
    }

    private static Vector2 CenterAt(float progress)
    {
        if (progress < 0) return Start + new Vector2(0, -progress);
        var angle = progress / Radius;
        return progress < Length
            ? Start + new Vector2(Radius - Radius * Mathf.Cos(angle), -Radius * Mathf.Sin(angle))
            : Start + new Vector2(Radius + progress - Length, -Radius);
    }
}
