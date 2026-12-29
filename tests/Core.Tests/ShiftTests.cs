namespace TrashTruck.Core.Tests;

public class ShiftTests
{
    [Fact]
    public void New_shift_has_every_stop_of_the_route_pending()
    {
        var first = new CollectionStop(wasteKg: 40);
        var second = new CollectionStop(wasteKg: 60);

        var shift = new Shift(new Route([first, second]));

        Assert.Equal([first, second], shift.PendingStops);
    }
}
