namespace TrashTruck.Core;

public sealed class Shift(Route route)
{
    public IReadOnlyList<CollectionStop> PendingStops { get; } = route.Stops;
}
