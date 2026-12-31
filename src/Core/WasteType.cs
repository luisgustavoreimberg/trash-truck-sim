namespace TrashTruck.Core;

public sealed record WasteType(decimal EnergyPricePerKg)
{
    /// <summary>The price is to be tuned with the whole shift playable.</summary>
    public static WasteType Residential { get; } = new(0.20m);
}
