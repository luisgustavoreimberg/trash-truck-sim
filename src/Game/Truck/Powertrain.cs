using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>What the powertrain puts on each driven wheel.</summary>
/// <param name="Torque">In N·m, positive forward.</param>
/// <param name="Inertia">Of the engine, felt by the wheel while the clutch ties them together, in kg·m².</param>
public readonly record struct WheelDrive(float Torque, float Inertia);

/// <summary>Engine, clutch and gearbox. The clutch is worked by the truck itself, in automatic and manual alike.</summary>
public sealed class Powertrain(Truck truck)
{
    private const float RpmPerRadian = 60 / Mathf.Tau;

    /// <summary>Engine speed over the limit at which the engine brake acts in full, in rpm.</summary>
    private const float GovernorRange = 100;

    private readonly Wheel[] _drivenWheels = [.. truck.Wheels.Where(w => w.Drives)];
    private float _shiftTimeLeft;

    /// <summary>-1 in reverse, 0 in neutral, from 1 up going forward.</summary>
    public int Gear { get; private set; } = 1;

    public float EngineRpm { get; private set; } = truck.Spec.IdleRpm;

    /// <summary>How hard the engine is being pushed, from 0 (coasting or changing gear) to 1 (all it has at this speed).</summary>
    public float EngineLoad { get; private set; }

    private TruckSpec Spec => truck.Spec;
    private float Throttle => Mathf.Clamp(truck.ObeyedCommands.Throttle, 0, 1);
    private float DownshiftRpm => Mathf.Lerp(Spec.DownshiftRpm.X, Spec.DownshiftRpm.Y, Throttle);

    public WheelDrive Step(float delta)
    {
        _shiftTimeLeft = Mathf.Max(0, _shiftTimeLeft - delta);
        var gear = _shiftTimeLeft > 0 ? Gear : ChooseGear();
        if (gear != Gear)
        {
            Gear = gear;
            _shiftTimeLeft = Spec.ShiftTime;
        }

        var ratio = Ratio(Gear);
        var shaftRpm = _drivenWheels.Average(w => w.AngularVelocity) * ratio * RpmPerRadian;
        if (Gear == 0 || _shiftTimeLeft > 0)
        {
            // Clutch open: the engine heads for the speed at which the new gear will take it.
            RevTowards(Mathf.Max(Spec.IdleRpm, shaftRpm), delta);
            EngineLoad = 0;
            return default;
        }

        // Only the gears made to pull away slip the clutch. In the others it would hide a lack of torque.
        var slippingRpm = Gear is 1 or < 0 ? Mathf.Lerp(Spec.IdleRpm, Spec.LaunchRpm, Throttle) : Spec.IdleRpm;
        var isTied = shaftRpm >= slippingRpm;
        if (isTied) EngineRpm = shaftRpm;
        else RevTowards(slippingRpm, delta);

        // Past the limit the governor cuts the fuel, so the engine brakes even with the throttle open.
        var overspeed = Mathf.Clamp((EngineRpm - Spec.MaxRpm) / GovernorRange, 0, 1);
        EngineLoad = Mathf.Min(Throttle, 1 - overspeed);
        var torque = Throttle * FullTorqueAt(EngineRpm) * Spec.DrivetrainEfficiency;
        if (isTied) torque -= (1 - EngineLoad) * EngineBrakeAt(EngineRpm);
        return new WheelDrive(
            torque * ratio / _drivenWheels.Length,
            isTied ? Spec.EngineInertia * ratio * ratio / _drivenWheels.Length : 0);
    }

    private void RevTowards(float rpm, float delta) =>
        EngineRpm = Mathf.MoveToward(EngineRpm, rpm, Spec.FreeRevRate * delta);

    private int ChooseGear()
    {
        var speed = truck.ForwardSpeed;
        if (truck.ObeyedCommands.Reverse)
            return Gear < 0 || speed < Spec.DirectionChangeSpeed ? -1 : 0;
        if (Gear <= 0 && speed < -Spec.DirectionChangeSpeed)
            return 0;

        if (truck.ObeyedCommands.ManualGear is { } asked)
        {
            asked = Mathf.Clamp(asked, 1, Spec.GearRatios.Length);
            return asked == Gear ? Gear : LowestSafeGear(asked);
        }
        return Gear <= 0 ? GearForSpeed() : ChooseAutomatically();
    }

    /// <summary>Where the gearbox picks up when the truck is already rolling, so that 1st does not brake it hard.</summary>
    private int GearForSpeed()
    {
        var gear = 1;
        while (gear < Spec.GearRatios.Length && RoadRpm(gear) > Spec.UpshiftRpm.X) gear++;
        return gear;
    }

    private int ChooseAutomatically()
    {
        var gear = Gear;
        while (gear > 1 && RoadRpm(gear) < DownshiftRpm) gear--;
        if (gear < Gear) return gear;

        // With the throttle released the gear stays, so the engine brake keeps working downhill.
        var wantsNext = Throttle > 0
            && gear < Spec.GearRatios.Length
            && RoadRpm(gear) > Mathf.Lerp(Spec.UpshiftRpm.X, Spec.UpshiftRpm.Y, Throttle);
        return LowestSafeGear(wantsNext && CanPull(gear + 1) ? gear + 1 : gear);
    }

    /// <summary>
    /// Whether the gear, with the current throttle, still gains speed on this slope and ground. It is judged at the
    /// speed left after the change, because a gear that cannot hold it would soon shift back down.
    /// </summary>
    private bool CanPull(int gear)
    {
        var gravity = truck.GetGravity();
        var rollingResistance = truck.Wheels.Average(w => w.Surface?.RollingResistance ?? 0) * gravity.Length();
        var coasting = gravity.Dot(-truck.GlobalBasis.Z) - rollingResistance;
        var speedAfterShift = truck.ForwardSpeed + Mathf.Min(0, coasting) * Spec.ShiftTime;

        var rpmAfterShift = RpmAt(speedAfterShift, gear);
        if (rpmAfterShift <= DownshiftRpm) return false;

        var torque = Throttle * FullTorqueAt(rpmAfterShift) * Spec.DrivetrainEfficiency;
        return torque * Ratio(gear) / Spec.WheelRadius / truck.Mass + coasting >= Spec.MinUpshiftAcceleration;
    }

    /// <summary>The first gear, from the asked one up, that does not push the engine past its limit.</summary>
    private int LowestSafeGear(int gear)
    {
        while (gear < Spec.GearRatios.Length && RoadRpm(gear) > Spec.MaxRpm) gear++;
        return gear;
    }

    /// <summary>Engine speed the gear asks for at the current road speed, free of any wheelspin.</summary>
    private float RoadRpm(int gear) => RpmAt(truck.ForwardSpeed, gear);

    private float RpmAt(float speed, int gear) => speed / Spec.WheelRadius * Ratio(gear) * RpmPerRadian;

    private float Ratio(int gear) => Spec.FinalDriveRatio * gear switch
    {
        < 0 => -Spec.ReverseRatio,
        0 => 0,
        _ => Spec.GearRatios[gear - 1],
    };

    private float FullTorqueAt(float rpm)
    {
        var curve = Spec.TorqueCurve;
        if (rpm <= curve[0].X) return curve[0].Y;
        for (var i = 1; i < curve.Length; i++)
        {
            if (rpm > curve[i].X) continue;
            return Mathf.Remap(rpm, curve[i - 1].X, curve[i].X, curve[i - 1].Y, curve[i].Y);
        }
        var last = curve[^1];
        return rpm < Spec.MaxRpm ? Mathf.Remap(rpm, last.X, Spec.MaxRpm, last.Y, 0) : 0;
    }

    private float EngineBrakeAt(float rpm) =>
        Mathf.Max(0, (rpm - Spec.IdleRpm) / (Spec.MaxRpm - Spec.IdleRpm)) * Spec.EngineBrakeTorque;
}
