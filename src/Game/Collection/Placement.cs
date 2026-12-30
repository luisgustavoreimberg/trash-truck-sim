using System.Collections.Generic;
using Godot;

namespace TrashTruck.Game;

/// <summary>What keeps the arm from picking a bin up.</summary>
public enum PlacementProblem
{
    OnLeftSide,
    TooFarBehind,
    TooFarAhead,
    TooClose,
    TooFar,
    Crooked,
    Moving,
}

/// <summary>Where a bin is as seen from the arm of a truck.</summary>
/// <param name="Ahead">How far the truck has to go forward to have the bin right beside the arm, in m.</param>
/// <param name="Side">From the middle of the truck to the bin, positive to the right, in m.</param>
/// <param name="AngleDegrees">Between the truck and the road the bin stands by, never negative.</param>
/// <param name="Speed">Of the truck, in m/s.</param>
public readonly record struct Placement(float Ahead, float Side, float AngleDegrees, float Speed)
{
    public static Placement Of(Truck truck, Bin bin)
    {
        var place = truck.Arm.GlobalTransform.AffineInverse() * bin.Place;
        var away = place.Basis.Z;
        return new(-place.Origin.Z, place.Origin.X, Mathf.RadToDeg(Mathf.Abs(Mathf.Atan2(away.Z, away.X))), truck.LinearVelocity.Length());
    }

    /// <summary>Everything the driver has to correct. The position is valid with none.</summary>
    public IReadOnlyList<PlacementProblem> ProblemsFor(TruckSpec spec)
    {
        // From the wrong side nothing else is worth correcting.
        if (Side < 0) return [PlacementProblem.OnLeftSide];

        var problems = new List<PlacementProblem>();
        if (Ahead > spec.ArmSlide) problems.Add(PlacementProblem.TooFarBehind);
        if (Ahead < -spec.ArmSlide) problems.Add(PlacementProblem.TooFarAhead);
        if (Side < spec.ArmReach.X) problems.Add(PlacementProblem.TooClose);
        if (Side > spec.ArmReach.Y) problems.Add(PlacementProblem.TooFar);
        if (AngleDegrees > spec.MaxCollectionAngleDegrees) problems.Add(PlacementProblem.Crooked);
        if (Speed > spec.MaxCollectionSpeed) problems.Add(PlacementProblem.Moving);
        return problems;
    }
}
