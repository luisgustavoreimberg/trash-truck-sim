namespace TrashTruck.Core;

public sealed class CollectionStop(double wasteKg, WasteType wasteType)
{
    public double WasteKg { get; } = wasteKg;
    public WasteType WasteType { get; } = wasteType;
}
