namespace TrashTruck.Core.Tests;

public class RouteTests
{
    [Fact]
    public void A_route_does_not_repeat_a_stop()
    {
        var stop = new CollectionStop(wasteKg: 40, WasteType.Residential);

        Assert.Throws<ArgumentException>(() => new Route([stop, stop]));
    }
}
