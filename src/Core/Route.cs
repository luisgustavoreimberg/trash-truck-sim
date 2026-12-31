namespace TrashTruck.Core;

public sealed class Route
{
    public Route(IEnumerable<CollectionStop> stops)
    {
        Stops = [.. stops];
        if (Stops.Distinct().Count() != Stops.Count) throw new ArgumentException("A stop is repeated.", nameof(stops));
    }

    public IReadOnlyList<CollectionStop> Stops { get; }
}
