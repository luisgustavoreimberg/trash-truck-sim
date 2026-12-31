namespace TrashTruck.Core.Tests;

public class ShiftPayTests
{
    private static readonly ServicePay Pay = new(Value: 1000, Xp: 100, CleanDrivingXp: 50);

    private static CollectionStop[] Stops(int count, double wasteKg = 100) =>
        [.. Enumerable.Range(0, count).Select(_ => new CollectionStop(wasteKg, WasteType.Residential))];

    private static Shift NewShift(IEnumerable<CollectionStop> stops, ServicePay? pay = null) =>
        new(new Route(stops), capacityKg: 10_000, pay ?? Pay);

    private static ShiftSummary End(Shift shift)
    {
        shift.End();
        return shift.Summary!;
    }

    [Fact]
    public void A_shift_under_way_has_no_summary() => Assert.Null(NewShift(Stops(1)).Summary);

    [Fact]
    public void Service_and_its_xp_are_paid_in_proportion_to_the_completed_stops()
    {
        var stops = Stops(10);
        var shift = NewShift(stops);
        foreach (var stop in stops.Take(6)) shift.Collect(stop);

        var summary = End(shift);

        Assert.Equal(600, summary.ServicePay);
        Assert.Equal(400, summary.Deduction);
        Assert.Equal(60, summary.ServiceXp);
    }

    [Fact]
    public void A_share_that_is_not_exact_is_rounded_and_still_adds_up()
    {
        var stops = Stops(3);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);

        var summary = End(shift);

        Assert.Equal(333.33m, summary.ServicePay);
        Assert.Equal(666.67m, summary.Deduction);
        Assert.Equal(33, summary.ServiceXp);
    }

    [Fact]
    public void Halves_are_rounded_away_from_zero()
    {
        var stops = Stops(2);
        var shift = NewShift(stops, new ServicePay(Value: 0.05m, Xp: 5, CleanDrivingXp: 0));
        shift.Collect(stops[0]);

        var summary = End(shift);

        Assert.Equal(0.03m, summary.ServicePay);
        Assert.Equal(0.02m, summary.Deduction);
        Assert.Equal(3, summary.ServiceXp);
    }

    [Fact]
    public void Energy_is_paid_by_weight_and_type_of_the_delivered_waste()
    {
        var stops = new[] { new CollectionStop(100, WasteType.Residential), new CollectionStop(10, new WasteType(EnergyPricePerKg: 1.5m)) };
        var shift = NewShift(stops);
        foreach (var stop in stops) shift.Collect(stop);
        shift.Unload();

        Assert.Equal(35, End(shift).EnergyPay);
    }

    [Fact]
    public void Undelivered_load_pays_no_energy_but_its_stops_count_as_completed()
    {
        var stops = Stops(2);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);
        shift.Unload();
        shift.Collect(stops[1]);

        var summary = End(shift);

        Assert.Equal(20, summary.EnergyPay);
        Assert.Equal(1000, summary.ServicePay);
    }

    [Fact]
    public void Energy_adds_up_over_several_unloadings_and_is_rounded_only_at_the_end()
    {
        // 0.005 each: rounded one by one they would make 0.02.
        var stops = Stops(2, wasteKg: 0.025);
        var shift = NewShift(stops);
        foreach (var stop in stops)
        {
            shift.Collect(stop);
            shift.Unload();
        }

        Assert.Equal(0.01m, End(shift).EnergyPay);
    }

    [Fact]
    public void Every_stop_completed_without_collision_earns_the_clean_driving_bonus()
    {
        var stops = Stops(2);
        var shift = NewShift(stops);
        foreach (var stop in stops) shift.Collect(stop);
        shift.Unload();

        var summary = End(shift);

        Assert.False(shift.HasCollided);
        Assert.Equal(50, summary.CleanDrivingXp);
        Assert.Equal(150, summary.Xp);
        Assert.Equal(1040, summary.Money);
    }

    [Fact]
    public void A_collision_loses_the_bonus_and_nothing_else()
    {
        var stops = Stops(2);
        var shift = NewShift(stops);
        foreach (var stop in stops) shift.Collect(stop);

        shift.RecordCollision();
        shift.RecordCollision();
        var summary = End(shift);

        Assert.True(shift.HasCollided);
        Assert.Equal(0, summary.CleanDrivingXp);
        Assert.Equal(100, summary.Xp);
        Assert.Equal(1000, summary.ServicePay);
    }

    [Fact]
    public void Pending_stops_give_no_bonus_even_without_collision()
    {
        var stops = Stops(2);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);

        Assert.Equal(0, End(shift).CleanDrivingXp);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Without_a_completed_stop_there_is_no_service_pay_xp_or_bonus(int stops)
    {
        var summary = End(NewShift(Stops(stops)));

        Assert.Equal(0, summary.Money);
        Assert.Equal(0, summary.Xp);
        Assert.Equal(1000, summary.Deduction);
    }

    [Fact]
    public void A_collision_after_the_end_does_not_count()
    {
        var stops = Stops(1);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);
        var summary = End(shift);

        shift.RecordCollision();

        Assert.False(shift.HasCollided);
        Assert.Equal(summary, shift.Summary);
        Assert.Equal(50, summary.CleanDrivingXp);
    }

    [Fact]
    public void Actions_after_the_end_leave_the_summary_alone()
    {
        var stops = Stops(2);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);
        var summary = End(shift);

        shift.Collect(stops[1]);
        shift.Unload();
        shift.End();

        Assert.Same(summary, shift.Summary);
        Assert.Equal(0, summary.EnergyPay);
        Assert.Equal(500, summary.ServicePay);
    }

    [Fact]
    public void A_route_does_not_repeat_a_stop()
    {
        var stop = Stops(1)[0];

        Assert.Throws<ArgumentException>(() => new Route([stop, stop]));
    }

    [Fact]
    public void Money_and_xp_of_ended_shifts_accumulate()
    {
        var earnings = new Earnings();
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var stops = Stops(1);
            var shift = NewShift(stops);
            shift.Collect(stops[0]);
            shift.Unload();
            shift.End();
            Assert.True(earnings.Credit(shift));
        }

        Assert.Equal(2040, earnings.Money);
        Assert.Equal(300, earnings.Xp);
    }

    [Fact]
    public void A_shift_is_credited_only_once_and_only_after_it_ended()
    {
        var earnings = new Earnings();
        var stops = Stops(1);
        var shift = NewShift(stops);
        shift.Collect(stops[0]);

        Assert.False(earnings.Credit(shift));
        Assert.Equal(0, earnings.Money);

        shift.End();
        Assert.True(earnings.Credit(shift));
        Assert.False(earnings.Credit(shift));

        Assert.Equal(1000, earnings.Money);
        Assert.Equal(150, earnings.Xp);
    }
}
