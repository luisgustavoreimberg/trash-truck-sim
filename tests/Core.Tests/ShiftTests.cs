namespace TrashTruck.Core.Tests;

public class ShiftTests
{
    [Fact]
    public void New_shift_has_every_stop_of_the_route_pending()
    {
        var first = new CollectionStop(wasteKg: 40);
        var second = new CollectionStop(wasteKg: 60);

        var shift = new Shift(new Route([first, second]), capacityKg: 100);

        Assert.Equal([first, second], shift.PendingStops);
    }

    [Fact]
    public void Next_stop_is_the_first_pending_stop_of_the_route()
    {
        var first = new CollectionStop(wasteKg: 40);
        var second = new CollectionStop(wasteKg: 60);

        var shift = new Shift(new Route([first, second]), capacityKg: 100);

        Assert.Same(first, shift.NextStop);

        shift.Collect(first);

        Assert.Same(second, shift.NextStop);
    }

    [Fact]
    public void Stops_can_be_collected_in_any_order()
    {
        var first = new CollectionStop(wasteKg: 40);
        var second = new CollectionStop(wasteKg: 60);
        var third = new CollectionStop(wasteKg: 50);
        var shift = new Shift(new Route([first, second, third]), capacityKg: 500);

        Assert.Null(shift.Collect(second));

        Assert.Equal([first, third], shift.PendingStops);
        Assert.Same(first, shift.NextStop);
        Assert.Equal(60, shift.PayloadKg);

        Assert.Null(shift.Collect(third));
        Assert.Null(shift.Collect(first));

        Assert.Empty(shift.PendingStops);
        Assert.Null(shift.NextStop);
        Assert.Equal(150, shift.PayloadKg);
    }

    [Fact]
    public void A_stop_cannot_be_collected_twice()
    {
        var stop = new CollectionStop(wasteKg: 40);
        var shift = new Shift(new Route([stop]), capacityKg: 100);
        shift.Collect(stop);

        Assert.Equal(CollectionRefusal.AlreadyCollected, shift.Collect(stop));

        Assert.Equal(40, shift.PayloadKg);
    }

    [Fact]
    public void A_bin_that_does_not_fit_whole_is_refused_and_changes_nothing()
    {
        var first = new CollectionStop(wasteKg: 60);
        var second = new CollectionStop(wasteKg: 40.01);
        var shift = new Shift(new Route([first, second]), capacityKg: 100);
        shift.Collect(first);

        Assert.Equal(CollectionRefusal.DoesNotFit, shift.Collect(second));

        Assert.Equal(60, shift.PayloadKg);
        Assert.Equal([second], shift.PendingStops);
        Assert.Equal(0, shift.DeliveredKg);

        shift.Unload();

        Assert.Null(shift.Collect(second));
    }

    [Fact]
    public void A_bin_that_fills_the_compactor_exactly_fits_despite_rounding()
    {
        var first = new CollectionStop(wasteKg: 0.1);
        var second = new CollectionStop(wasteKg: 0.2);
        var shift = new Shift(new Route([first, second]), capacityKg: 0.3);
        shift.Collect(first);

        Assert.Null(shift.Collect(second));
    }

    [Fact]
    public void An_already_collected_stop_is_reported_as_such_even_with_a_full_compactor()
    {
        var stop = new CollectionStop(wasteKg: 100);
        var shift = new Shift(new Route([stop]), capacityKg: 100);
        shift.Collect(stop);

        Assert.Equal(CollectionRefusal.AlreadyCollected, shift.Collect(stop));
    }

    [Fact]
    public void Unloading_empties_the_compactor_and_adds_up_the_delivered_weight()
    {
        var first = new CollectionStop(wasteKg: 80);
        var second = new CollectionStop(wasteKg: 70);
        var shift = new Shift(new Route([first, second]), capacityKg: 100);
        shift.Collect(first);

        Assert.True(shift.Unload());

        Assert.Equal(0, shift.PayloadKg);
        Assert.Equal(80, shift.DeliveredKg);

        Assert.Null(shift.Collect(second));
        Assert.True(shift.Unload());

        Assert.Equal(0, shift.PayloadKg);
        Assert.Equal(150, shift.DeliveredKg);
    }

    [Fact]
    public void Unloading_an_empty_compactor_is_accepted_and_delivers_nothing()
    {
        var shift = new Shift(new Route([new CollectionStop(wasteKg: 40)]), capacityKg: 100);

        Assert.True(shift.Unload());

        Assert.Equal(0, shift.DeliveredKg);
    }

    [Fact]
    public void Shift_can_be_ended_with_stops_pending_and_waste_on_board()
    {
        var first = new CollectionStop(wasteKg: 40);
        var second = new CollectionStop(wasteKg: 60);
        var shift = new Shift(new Route([first, second]), capacityKg: 100);
        shift.Collect(first);
        Assert.False(shift.IsEnded);

        Assert.True(shift.End());

        Assert.True(shift.IsEnded);
        Assert.Equal([second], shift.PendingStops);
        Assert.Equal(40, shift.PayloadKg);
        Assert.Equal(0, shift.DeliveredKg);
    }

    [Fact]
    public void Shift_can_be_ended_with_no_stop_collected()
    {
        var stop = new CollectionStop(wasteKg: 40);
        var shift = new Shift(new Route([stop]), capacityKg: 100);

        Assert.True(shift.End());

        Assert.Equal([stop], shift.PendingStops);
        Assert.Equal(0, shift.DeliveredKg);
    }

    [Fact]
    public void Shift_can_be_ended_after_every_stop_was_collected_and_delivered()
    {
        var stop = new CollectionStop(wasteKg: 40);
        var shift = new Shift(new Route([stop]), capacityKg: 100);
        shift.Collect(stop);
        shift.Unload();

        Assert.True(shift.End());

        Assert.Empty(shift.PendingStops);
        Assert.Equal(0, shift.PayloadKg);
        Assert.Equal(40, shift.DeliveredKg);
    }

    [Fact]
    public void An_ended_shift_cannot_be_ended_again()
    {
        var shift = new Shift(new Route([]), capacityKg: 100);
        shift.End();

        Assert.False(shift.End());

        Assert.True(shift.IsEnded);
    }

    [Fact]
    public void An_ended_shift_refuses_collection_before_any_other_reason()
    {
        var collected = new CollectionStop(wasteKg: 40);
        var fitting = new CollectionStop(wasteKg: 10);
        var oversized = new CollectionStop(wasteKg: 500);
        var shift = new Shift(new Route([collected, fitting, oversized]), capacityKg: 100);
        shift.Collect(collected);
        shift.End();

        Assert.Equal(CollectionRefusal.ShiftEnded, shift.Collect(fitting));
        Assert.Equal(CollectionRefusal.ShiftEnded, shift.Collect(collected));
        Assert.Equal(CollectionRefusal.ShiftEnded, shift.Collect(oversized));

        Assert.Equal(40, shift.PayloadKg);
        Assert.Equal([fitting, oversized], shift.PendingStops);
    }

    [Fact]
    public void An_ended_shift_refuses_to_unload()
    {
        var stop = new CollectionStop(wasteKg: 40);
        var shift = new Shift(new Route([stop]), capacityKg: 100);
        shift.Collect(stop);
        shift.End();

        Assert.False(shift.Unload());

        Assert.Equal(40, shift.PayloadKg);
        Assert.Equal(0, shift.DeliveredKg);
    }

    [Fact]
    public void Collecting_a_stop_from_outside_the_route_is_a_programming_error()
    {
        var shift = new Shift(new Route([new CollectionStop(wasteKg: 40)]), capacityKg: 100);

        Assert.Throws<ArgumentException>(() => shift.Collect(new CollectionStop(wasteKg: 40)));

        Assert.Equal(0, shift.PayloadKg);
    }

    [Fact]
    public void Asking_whether_a_stop_can_be_collected_changes_nothing()
    {
        var first = new CollectionStop(wasteKg: 60);
        var second = new CollectionStop(wasteKg: 50);
        var shift = new Shift(new Route([first, second]), capacityKg: 100);

        Assert.Null(shift.RefusalFor(first));

        Assert.Equal([first, second], shift.PendingStops);
        Assert.Equal(0, shift.PayloadKg);
    }

    [Fact]
    public void Asking_gives_the_same_reason_as_trying_to_collect()
    {
        var first = new CollectionStop(wasteKg: 60);
        var second = new CollectionStop(wasteKg: 50);
        var shift = new Shift(new Route([first, second]), capacityKg: 100);
        shift.Collect(first);

        Assert.Equal(CollectionRefusal.AlreadyCollected, shift.RefusalFor(first));
        Assert.Equal(CollectionRefusal.DoesNotFit, shift.RefusalFor(second));

        shift.Unload();
        Assert.Null(shift.RefusalFor(second));

        shift.End();
        Assert.Equal(CollectionRefusal.ShiftEnded, shift.RefusalFor(second));
    }

    [Fact]
    public void Asking_about_a_stop_from_outside_the_route_is_a_programming_error()
    {
        var shift = new Shift(new Route([]), capacityKg: 100);

        Assert.Throws<ArgumentException>(() => shift.RefusalFor(new CollectionStop(wasteKg: 40)));
    }

    [Fact]
    public void Only_a_shift_under_way_with_something_on_board_has_a_load_to_deliver()
    {
        var stop = new CollectionStop(wasteKg: 40);
        var shift = new Shift(new Route([stop]), capacityKg: 100);
        Assert.False(shift.HasLoadToDeliver);

        shift.Collect(stop);
        Assert.True(shift.HasLoadToDeliver);

        shift.End();
        Assert.False(shift.HasLoadToDeliver);
        Assert.False(shift.Unload());
        Assert.Equal(40, shift.PayloadKg);
    }
}
