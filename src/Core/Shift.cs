namespace TrashTruck.Core;

public sealed class Shift(Route route, double capacityKg, ServiceTerms terms)
{
    // Sums of doubles can overshoot an exact fit by a few ulps (0.1 + 0.2 > 0.3).
    private const double RoundingToleranceKg = 1e-9;

    private readonly HashSet<CollectionStop> _collected = [];
    private readonly List<CollectionStop> _onBoard = [];
    private decimal _energyPay;

    public IReadOnlyList<CollectionStop> PendingStops => [.. route.Stops.Where(s => !_collected.Contains(s))];

    public CollectionStop? NextStop => route.Stops.FirstOrDefault(s => !_collected.Contains(s));

    public double PayloadKg { get; private set; }

    public double DeliveredKg { get; private set; }

    public bool IsEnded { get; private set; }

    public bool HasCollided { get; private set; }

    public void RecordCollision()
    {
        if (!IsEnded) HasCollided = true;
    }

    /// <summary>Null until the shift ends.</summary>
    public ShiftSummary? Summary { get; private set; }

    public bool End()
    {
        if (IsEnded) return false;

        IsEnded = true;
        Summary = Summarize();
        return true;
    }

    private ShiftSummary Summarize()
    {
        var completed = _collected.Count;
        var total = route.Stops.Count;
        // Multiplied before dividing, so that an exact share stays exact.
        decimal Share(decimal whole, int decimals) =>
            completed == 0 ? 0 : Math.Round(whole * completed / total, decimals, MidpointRounding.AwayFromZero);

        var servicePay = Share(terms.Value, 2);
        var isClean = completed > 0 && completed == total && !HasCollided;
        return new(
            servicePay,
            terms.Value - servicePay,
            Math.Round(_energyPay, 2, MidpointRounding.AwayFromZero),
            (int)Share(terms.Xp, 0),
            isClean ? terms.CleanDrivingXp : 0);
    }

    /// <summary>Whether an unloading would deliver anything. An empty one is accepted all the same.</summary>
    public bool HasLoadToDeliver => !IsEnded && PayloadKg > 0;

    public bool Unload()
    {
        if (IsEnded) return false;

        DeliveredKg += PayloadKg;
        _energyPay += _onBoard.Sum(s => (decimal)s.WasteKg * s.WasteType.EnergyPricePerKg);
        _onBoard.Clear();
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
        _onBoard.Add(stop);
        PayloadKg += stop.WasteKg;
        return null;
    }
}
