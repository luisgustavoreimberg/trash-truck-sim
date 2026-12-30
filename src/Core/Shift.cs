namespace TrashTruck.Core;

public sealed class Shift(Route route, double capacityKg)
{
    // Sums of doubles can overshoot an exact fit by a few ulps (0.1 + 0.2 > 0.3).
    private const double RoundingToleranceKg = 1e-9;

    private readonly HashSet<CollectionStop> _collected = [];

    public IReadOnlyList<CollectionStop> PendingStops => [.. route.Stops.Where(s => !_collected.Contains(s))];

    public CollectionStop? NextStop => route.Stops.FirstOrDefault(s => !_collected.Contains(s));

    public double PayloadKg { get; private set; }

    public double DeliveredKg { get; private set; }

    public bool IsEnded { get; private set; }

    public bool End()
    {
        if (IsEnded) return false;

        IsEnded = true;
        return true;
    }

    /// <summary>Whether an unloading would deliver anything. An empty one is accepted all the same.</summary>
    public bool HasLoadToDeliver => !IsEnded && PayloadKg > 0;

    public bool Unload()
    {
        if (IsEnded) return false;

        DeliveredKg += PayloadKg;
        PayloadKg = 0;
        return true;
    }

    /// <summary>Why the stop cannot be collected now, or null if it can. Changes nothing.</summary>
    public CollectionRefusal? RefusalFor(CollectionStop stop)
    {
        if (!route.Stops.Contains(stop)) throw new ArgumentException("The stop is not part of the route.", nameof(stop));
        if (IsEnded) return CollectionRefusal.ShiftEnded;
        if (_collected.Contains(stop)) return CollectionRefusal.AlreadyCollected;
        if (PayloadKg + stop.WasteKg > capacityKg + RoundingToleranceKg) return CollectionRefusal.DoesNotFit;
        return null;
    }

    public CollectionRefusal? Collect(CollectionStop stop)
    {
        if (RefusalFor(stop) is { } refusal) return refusal;

        _collected.Add(stop);
        PayloadKg += stop.WasteKg;
        return null;
    }
}
