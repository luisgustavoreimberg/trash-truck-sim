using System.Collections.Generic;
using Godot;

namespace TrashTruck.Game;

/// <summary>What keeps the truck from unloading.</summary>
public enum BayProblem
{
    /// <summary>With its front to the plant, not its rear.</summary>
    FacingPlant,
    TooFarBack,
    TooFarForward,
    TooFarLeft,
    TooFarRight,
    Crooked,
    Moving,
}

/// <summary>Where the unloading bay of the plant is as seen from a truck.</summary>
/// <param name="Ahead">How far the truck has to go forward to be in the middle of the bay, in m. Negative to back up.</param>
/// <param name="Side">How far the middle of the bay is to the right of the truck, in m.</param>
/// <param name="AngleDegrees">Between the truck and the bay, never negative.</param>
/// <param name="Speed">Of the truck, in m/s.</param>
public readonly record struct BayPlacement(float Ahead, float Side, float AngleDegrees, float Speed)
{
    /// <param name="bay">Its front is where the front of an unloading truck points: away from the plant.</param>
    public static BayPlacement Of(Truck truck, Transform3D bay)
    {
        var place = truck.GlobalTransform.AffineInverse() * bay;
        var back = place.Basis.Z;
        return new(-place.Origin.Z, place.Origin.X, Mathf.RadToDeg(Mathf.Abs(Mathf.Atan2(back.X, back.Z))), truck.LinearVelocity.Length());
    }

    /// <summary>Everything the driver has to correct. The position is valid with none.</summary>
    public IReadOnlyList<BayProblem> ProblemsFor(TruckSpec spec)
    {
        // The other way round, the rest would be told backwards.
        if (AngleDegrees > 90) return [BayProblem.FacingPlant];

        var problems = new List<BayProblem>();
        if (Ahead > spec.BayTolerance.Y) problems.Add(BayProblem.TooFarBack);
        if (Ahead < -spec.BayTolerance.Y) problems.Add(BayProblem.TooFarForward);
        if (Side > spec.BayTolerance.X) problems.Add(BayProblem.TooFarLeft);
        if (Side < -spec.BayTolerance.X) problems.Add(BayProblem.TooFarRight);
        if (AngleDegrees > spec.MaxBayAngleDegrees) problems.Add(BayProblem.Crooked);
        if (Speed > spec.MaxCollectionSpeed) problems.Add(BayProblem.Moving);
        return problems;
    }
}
