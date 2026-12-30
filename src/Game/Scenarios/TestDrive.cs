using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>One truck driven by a script through the player's commands, with everything it did on record.</summary>
public sealed class TestDrive
{
    private readonly Func<TestDrive, TruckCommands> _driver;
    private readonly List<Sample> _samples = [];

    /// <param name="driver">Asked every physics tick what to do next.</param>
    public TestDrive(string name, Truck truck, Func<TestDrive, TruckCommands> driver, float endsAt)
    {
        Name = name;
        Truck = truck;
        _driver = driver;
        EndsAt = endsAt;
        // Trucks touch the ground but not each other, so many can share the same place.
        truck.CollisionLayer = 0;
    }

    public string Name { get; }
    public Truck Truck { get; }
    public float Time { get; private set; }
    public float EndsAt { get; }
    public bool HasEnded => Time >= EndsAt;
    public IReadOnlyList<Sample> Samples => _samples;

    public void Advance(float delta)
    {
        if (HasEnded) return;
        Time += delta;
        _samples.Add(Sample.Of(Truck, Time));
        Truck.Commands = _driver(this);
        if (HasEnded) Truck.ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    public Recording Between(float from, float to) => new([.. _samples.Where(s => s.Time >= from && s.Time < to)]);

    /// <summary>Everything from the given moment until the truck first stops.</summary>
    public Recording UntilStop(float from) =>
        new([.. _samples.Where(s => s.Time >= from).TakeWhile(s => s.Speed > 0.05f)]);

    /// <summary>Throttle that brings the truck to a speed and keeps it there.</summary>
    public float ThrottleFor(float speed) => Mathf.Clamp((speed - Truck.ForwardSpeed) * 3, 0, 1);

    /// <summary>Brake that keeps a truck going downhill from passing a speed.</summary>
    public float BrakeFor(float speed) => Mathf.Clamp(Truck.ForwardSpeed - speed, 0, 1);
}

public readonly record struct WheelSample(float Load, float Compression, float TreadSpeed, float BrakeTemperatureC, bool IsFront, Surface? Surface);

public readonly record struct Sample(
    float Time, Vector3 Position, Basis Basis, Vector3 Velocity, Vector3 Spin, TruckCommands Commands, int Gear, float EngineRpm, float EngineLoad,
    WheelSample[] Wheels)
{
    public static Sample Of(Truck truck, float time) => new(
        time, truck.GlobalPosition, truck.GlobalBasis, truck.LinearVelocity, truck.AngularVelocity,
        truck.Commands, truck.Powertrain.Gear, truck.Powertrain.EngineRpm, truck.Powertrain.EngineLoad,
        [.. truck.Wheels.Select(w => new WheelSample(
            w.LoadNewtons, w.Compression, w.AngularVelocity * truck.Spec.WheelRadius, w.Brake.TemperatureC, w.Steers, w.Surface))]);

    public float Steering => Commands.Steering;
    public float Speed => Velocity.Length();
    public float ForwardSpeed => -Velocity.Dot(Basis.Z);
    public bool IsOnRoad => Wheels.All(w => w.Surface is { IsRoad: true });
    /// <summary>Some wheel touches ground that is not road. A wheel lifted by the curve does not count.</summary>
    public bool HasLeftRoad => Wheels.Any(w => w.Surface is { IsRoad: false });
    public bool IsFinite => Position.IsFinite() && Basis.IsFinite() && Velocity.IsFinite() && Spin.IsFinite()
        && Wheels.All(w => float.IsFinite(w.Load + w.Compression + w.TreadSpeed));

    /// <summary>Lean of the body to either side.</summary>
    public float RollDegrees => Mathf.RadToDeg(Mathf.Abs(Mathf.Asin(Basis.X.Y)));

    /// <summary>Average compression of the rear wheels minus that of the front ones.</summary>
    public float RearSag => Wheels.Where(w => !w.IsFront).Average(w => w.Compression)
        - Wheels.Where(w => w.IsFront).Average(w => w.Compression);
}

/// <summary>A stretch of a test drive.</summary>
public sealed class Recording(IReadOnlyList<Sample> samples)
{
    public IReadOnlyList<Sample> Samples => samples;
    public Sample First => samples[0];
    public Sample Last => samples[^1];

    public float MinWheelLoad => samples.Min(s => s.Wheels.Min(w => w.Load));
    public float TopSpeed => samples.Max(s => s.Speed);
    public float TopSpin => samples.Max(s => s.Spin.Length());

    /// <summary>Gear changes, in order. A lower gear after a higher one is a downshift.</summary>
    public IReadOnlyList<(int From, int To, float Time)> Shifts => [.. samples.Zip(samples.Skip(1), (a, b) => (From: a.Gear, To: b.Gear, b.Time))
        .Where(shift => shift.From != shift.To)];

    /// <summary>Average forward acceleration while the engine runs within a range, in m/s².</summary>
    public float AccelerationBetweenRpm(float from, float to) => samples.Zip(samples.Skip(1))
        .Where(pair => pair.First.EngineRpm >= from && pair.First.EngineRpm < to)
        .Average(pair => (pair.Second.ForwardSpeed - pair.First.ForwardSpeed) / (pair.Second.Time - pair.First.Time));

    /// <summary>Farthest horizontal distance from where the stretch began.</summary>
    public float Drift => samples.Max(s => Flat(s.Position - First.Position).Length());

    /// <summary>Farthest the truck came back from the farthest point it had reached, in m.</summary>
    public float RollBack
    {
        get
        {
            var forward = -First.Basis.Z;
            var farthest = float.MinValue;
            return samples.Max(s =>
            {
                var progress = s.Position.Dot(forward);
                farthest = Mathf.Max(farthest, progress);
                return farthest - progress;
            });
        }
    }

    public float RotationRangeDegrees => samples.Max(s =>
        Mathf.RadToDeg(s.Basis.GetRotationQuaternion().AngleTo(First.Basis.GetRotationQuaternion())));

    /// <summary>Largest movement of any single wheel, which also exposes pitch and roll oscillation.</summary>
    public float WheelTravelRange => Enumerable.Range(0, First.Wheels.Length)
        .Max(i => samples.Max(s => s.Wheels[i].Compression) - samples.Min(s => s.Wheels[i].Compression));

    public float HottestBrakeC => samples.Max(s => s.Wheels.Max(w => w.BrakeTemperatureC));

    /// <summary>Time with two or more wheels off the ground.</summary>
    public float SecondsOnTwoWheels => samples.Zip(samples.Skip(1))
        .Where(pair => pair.First.Wheels.Count(w => w.Load <= 0) >= 2).Sum(pair => pair.Second.Time - pair.First.Time);

    /// <summary>Largest jump in the tread speed of a wheel from one physics tick to the next, in m/s.</summary>
    public float TreadFlutter => samples.Zip(samples.Skip(1))
        .Max(pair => pair.First.Wheels.Zip(pair.Second.Wheels, (a, b) => Math.Abs(b.TreadSpeed - a.TreadSpeed)).Max());

    /// <summary>How much faster than the truck the fastest tread runs, in m/s.</summary>
    public float TopWheelspin => samples.Max(s => s.Wheels.Max(w => w.TreadSpeed - s.ForwardSpeed));

    public float MaxTiltDegreesFrom(Vector3 up) => samples.Max(s => Mathf.RadToDeg(s.Basis.Y.AngleTo(up)));

    /// <summary>Turn of the direction of travel per meter travelled, in rad/m. Unlike yaw rate, it does not fall just because the truck slowed down.</summary>
    public float PathCurvature
    {
        get
        {
            var turned = Mathf.Abs(Flat(First.Velocity).AngleTo(Flat(Last.Velocity)));
            var travelled = samples.Zip(samples.Skip(1), (a, b) => Flat(b.Position - a.Position).Length()).Sum();
            return turned / travelled;
        }
    }

    public static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
