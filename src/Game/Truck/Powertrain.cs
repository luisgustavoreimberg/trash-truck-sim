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

    private readonly Wheel[] _drivenWheels = [.. truck.Wheels.Where(w => w.Drives)];
    private float _shiftTimeLeft;

    /// <summary>-1 in reverse, 0 in neutral, from 1 up going forward.</summary>
    public int Gear { get; private set; } = 1;

    public float EngineRpm { get; private set; } = truck.Spec.IdleRpm;

    private TruckSpec Spec => truck.Spec;
    private float Throttle => Mathf.Clamp(truck.Commands.Throttle, 0, 1);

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
            return default;
        }

        var slippingRpm = Mathf.Lerp(Spec.IdleRpm, Spec.LaunchRpm, Throttle);
        var isTied = shaftRpm >= slippingRpm;
        if (isTied) EngineRpm = shaftRpm;
        else RevTowards(slippingRpm, delta);

        var torque = Throttle * FullTorqueAt(EngineRpm) * Spec.DrivetrainEfficiency;
        if (isTied) torque -= (1 - Throttle) * EngineBrakeAt(EngineRpm);
        return new WheelDrive(
            torque * ratio / _drivenWheels.Length,
            isTied ? Spec.EngineInertia * ratio * ratio / _drivenWheels.Length : 0);
    }

    private void RevTowards(float rpm, float delta) =>
        EngineRpm = Mathf.MoveToward(EngineRpm, rpm, Spec.FreeRevRate * delta);

    private int ChooseGear()
    {
        var speed = truck.ForwardSpeed;
        if (truck.Commands.Reverse)
            return Gear < 0 || speed < Spec.DirectionChangeSpeed ? -1 : 0;
        if (Gear <= 0 && speed < -Spec.DirectionChangeSpeed)
            return 0;

        if (truck.Commands.ManualGear is { } asked)
        {
            asked = Mathf.Clamp(asked, 1, Spec.GearRatios.Length);
            return asked == Gear ? Gear : LowestSafeGear(asked);
        }
        return Gear <= 0 ? LowestSafeGear(1) : ChooseAutomatically();
    }

    private int ChooseAutomatically()
    {
        var gear = Gear;
        while (gear > 1 && RoadRpm(gear) < Mathf.Lerp(Spec.DownshiftRpm.X, Spec.DownshiftRpm.Y, Throttle)) gear--;
        if (gear < Gear) return gear;

        // With the throttle released the gear stays, so the engine brake keeps working downhill.
        var wantsNext = Throttle > 0
            && gear < Spec.GearRatios.Length
            && RoadRpm(gear) > Mathf.Lerp(Spec.UpshiftRpm.X, Spec.UpshiftRpm.Y, Throttle);
        return wantsNext && CanPull(gear + 1) ? gear + 1 : gear;
    }

    /// <summary>Whether the gear, at full throttle, still gains speed on the slope the truck is on.</summary>
    private bool CanPull(int gear)
    {
        var force = FullTorqueAt(RoadRpm(gear)) * Spec.DrivetrainEfficiency * Ratio(gear) / Spec.WheelRadius;
        var pullOfSlope = truck.GetGravity().Dot(-truck.GlobalBasis.Z);
        return force / truck.Mass + pullOfSlope >= Spec.MinUpshiftAcceleration;
    }

    /// <summary>The first gear, from the asked one up, that does not push the engine past its limit.</summary>
    private int LowestSafeGear(int gear)
    {
        while (gear < Spec.GearRatios.Length && RoadRpm(gear) > Spec.MaxRpm) gear++;
        return gear;
    }

    /// <summary>Engine speed the gear asks for at the current road speed, free of any wheelspin.</summary>
    private float RoadRpm(int gear) => truck.ForwardSpeed / Spec.WheelRadius * Ratio(gear) * RpmPerRadian;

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
        return 0;
    }

    private float EngineBrakeAt(float rpm) =>
        Mathf.Max(0, (rpm - Spec.IdleRpm) / (Spec.MaxRpm - Spec.IdleRpm)) * Spec.EngineBrakeTorque;
}
