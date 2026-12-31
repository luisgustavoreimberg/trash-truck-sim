namespace TrashTruck.Core;

/// <summary>Money and XP gathered from ended shifts.</summary>
public sealed class Earnings
{
    private readonly HashSet<Shift> _credited = [];

    public decimal Money { get; private set; }

    public int Xp { get; private set; }

    /// <summary>False, and nothing changes, for a shift that has not ended or was already credited.</summary>
    public bool Credit(Shift shift)
    {
        if (shift.Summary is not { } summary || !_credited.Add(shift)) return false;

        Money += summary.Money;
        Xp += summary.Xp;
        return true;
    }
}
