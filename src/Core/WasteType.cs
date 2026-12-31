namespace TrashTruck.Core;

public sealed record WasteType(decimal EnergyPricePerKg)
{
    public static WasteType Residential { get; } = new(0.20m);
}
