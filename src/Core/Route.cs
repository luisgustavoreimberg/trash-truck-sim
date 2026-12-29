namespace TrashTruck.Core;

public sealed class Route(IEnumerable<CollectionStop> stops)
{
    public IReadOnlyList<CollectionStop> Stops { get; } = [.. stops];
}
