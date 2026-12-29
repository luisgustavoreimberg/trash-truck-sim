using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Drives several trucks at once through the player's commands, checks how they behave and exits with 0 or 1.
/// The large flat pads exist only here: they let trucks differ in surface alone, without bumps or edges.
/// </summary>
public partial class PhysicsScenarios : Node3D
{
    private const float SettledAt = 4;
    private const float ReleasedAt = 9;
    private const float BrakedAgainAt = 10.2f;
    private const float ManeuverAt = 12;
    /// <summary>The suspension needs this long to rest after a sudden stop on the ramp.</summary>
    private const float SettlingTime = 5;
    private const float EndsAt = 22;

    private const float BrakingEntrySpeed = 14;
    private const float CornerEntrySpeed = 10;
    private const float ModerateCurveSpeed = 8;
    private const float ExcessiveCurveSpeed = 16;

    [Export] public PackedScene TruckScene { get; set; } = null!;

    private readonly List<TestDrive> _drives = [];
    private float _elapsed;
    private bool _passed = true;

    public override void _Ready()
    {
        foreach (var spot in GetNode("TestTrack/Spots").GetChildren().Cast<Marker3D>())
            Launch(spot.Name, spot.GlobalTransform, _ => new(Brake: 1));

        Launch("Rampa", Spot("Ramp"), d => new(Brake: d.Time is > ReleasedAt and < BrakedAgainAt ? 0 : 1));
        Launch("Sem tipo", Pad("UnmarkedPad"), _ => new(Brake: 1));

        Launch("Asfalto", Pad("AsphaltPad"), d => BrakeAtManeuver(d, 1));
        Launch("Terra", Pad("DirtPad"), d => BrakeAtManeuver(d, 1));
        Launch("Freio leve", Pad("AsphaltPad"), d => BrakeAtManeuver(d, 0.3f));

        Launch("Curva moderada", Spot("Flat").Translated(Vector3.Forward * 20), d => FollowCurve(d, ModerateCurveSpeed));
        Launch("Curva excessiva", Spot("Flat").Translated(Vector3.Forward * 20), d => FollowCurve(d, ExcessiveCurveSpeed));

        Launch("Curva livre", Pad("AsphaltPad"), d => Corner(d, brake: 0));
        Launch("Curva freando", Pad("AsphaltPad"), d => Corner(d, brake: 1));
        Launch("Volante no limite", Pad("AsphaltPad"), d => d.Time < ManeuverAt
            ? new(d.ThrottleFor(ExcessiveCurveSpeed))
            : new(Steering: 1));

        // Moderate steering held with throttle, and a sudden reversal, load the outer tires more than full lock does.
        Launch("Curva sustentada", Pad("AsphaltPad"), d => new(
            d.ThrottleFor(ExcessiveCurveSpeed), Steering: d.Time < ManeuverAt ? 0 : 0.35f));
        Launch("Desvio brusco", Pad("AsphaltPad"), d => new(
            d.ThrottleFor(ExcessiveCurveSpeed), Steering: d.Time < ManeuverAt ? 0 : d.Time < ManeuverAt + 1.2f ? 0.35f : -0.35f));

        Launch("Baixa velocidade", Pad("AsphaltPad"), d => d.Time switch
        {
            < 2 => new(Brake: 1),
            < ManeuverAt => new(d.ThrottleFor(1), Steering: 0.5f),
            < 14 => new(Brake: 0.3f, Steering: 0.5f),
            _ => new(),
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        // An exception here would only be logged and the run would never end, so it has to count as a failure.
        try
        {
            _elapsed += (float)delta;
            foreach (var drive in _drives) drive.Advance((float)delta);
            if (_elapsed < EndsAt) return;

            CheckGround();
            CheckParking();
            CheckRamp();
            CheckBraking();
            CheckCurve();
            CheckCombinedGrip();
            CheckLowSpeed();
            CheckNothingExplodes();
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
            _passed = false;
        }

        GD.Print(_passed ? "APROVADO" : "REPROVADO");
        GetTree().Quit(_passed ? 0 : 1);
        SetPhysicsProcess(false);
    }

    private static TruckCommands BrakeAtManeuver(TestDrive drive, float brake) => drive.Time < ManeuverAt
        ? new(drive.ThrottleFor(BrakingEntrySpeed))
        : new(Brake: brake);

    private static TruckCommands Corner(TestDrive drive, float brake) => drive.Time < ManeuverAt
        ? new(drive.ThrottleFor(CornerEntrySpeed), Steering: drive.Time < ManeuverAt - 2 ? 0 : 0.2f)
        : new(Brake: brake, Steering: 0.2f);

    private static TruckCommands FollowCurve(TestDrive drive, float speed)
    {
        var hasFinished = CurveLine.ProgressAt(drive.Truck.GlobalPosition) > 45;
        var hasLeftRoad = drive.Samples.Any(s => s.HasLeftRoad);
        return hasFinished || hasLeftRoad
            ? new(Brake: 1)
            : new(drive.ThrottleFor(speed), Steering: CurveLine.SteeringFor(drive.Truck));
    }

    private void CheckGround()
    {
        var unmarked = GetNode("TestTrack").GetChildren().OfType<CsgShape3D>()
            .Count(ground => ground.UseCollision && Surface.Of(ground) is null);
        Check("Pista: pisos sem tipo definido", unmarked, count => count == 0, "pisos");

        var stray = Drive("Sem tipo").Samples[^1];
        Check("Piso sem tipo não conta como via", stray.Wheels.Count(w => w.Surface is not null), count => count == 0, "rodas");
        Check("Piso sem tipo ainda sustenta o caminhão", stray.Wheels.Min(w => w.Load), load => load > 0, "N na roda mais leve");
    }

    private void CheckParking()
    {
        foreach (var spot in GetNode("TestTrack/Spots").GetChildren().Cast<Marker3D>())
        {
            var parked = Drive(spot.Name).Between(SettledAt, ReleasedAt);
            var distance = Recording.Flat(parked.Last.Position - spot.GlobalPosition).Length();
            Check($"{spot.Name}: todas as rodas apoiadas", parked.MinWheelLoad, load => load > 0, "N na roda mais leve");
            Check($"{spot.Name}: sobre a via, não na grama", parked.Last.Wheels.Count(w => w.Surface is { IsRoad: true }), count => count == 4, "rodas");
            Check($"{spot.Name}: não tomba", parked.MaxTiltDegreesFrom(spot.GlobalBasis.Y), tilt => tilt < 10, "graus");
            Check($"{spot.Name}: não desliza", parked.Drift, drift => drift < 0.01f, "m");
            Check($"{spot.Name}: não treme", parked.WheelTravelRange, range => range < 0.001f, "m de curso das rodas");
            Check($"{spot.Name}: não gira", parked.RotationRangeDegrees, range => range < 0.1f, "graus");
            Check($"{spot.Name}: assenta onde caiu", distance, d => d < 0.3f, "m");
        }

        var flat = Drive("Flat");
        var weight = flat.Truck.Mass * flat.Truck.GetGravity().Length();
        var flatSample = flat.Samples[^1];
        var sag = flatSample.RearSag;
        Check("Flat: rodas sustentam o peso", flatSample.Wheels.Sum(w => w.Load) / weight, ratio => Math.Abs(ratio - 1) < 0.02f, "do peso");
        Check("Flat: caminhão nivelado", sag, s => Math.Abs(s) < 0.005f, "m a mais atrás");
        Check("Ramp: traseira cede mais que no plano", Drive("Ramp").Samples[^1].RearSag - sag, s => s > 0.02f, "m");
    }

    private void CheckRamp()
    {
        var ramp = Drive("Rampa");
        var longHold = Drive("Ramp").Between(SettledAt, EndsAt);
        Check("Rampa: freio segura por muito tempo", longHold.Drift * 1000, mm => mm < 1, "mm em 18 s");
        Check("Rampa: sem freio, desce", ramp.Between(ReleasedAt, BrakedAgainAt).Drift, distance => distance > 1, "m");
        Check("Rampa: desce de ré", ramp.Between(ReleasedAt, BrakedAgainAt).Last.ForwardSpeed, speed => speed < -1, "m/s");
        var held = ramp.Between(BrakedAgainAt + SettlingTime, EndsAt);
        Check("Rampa: freio para e volta a segurar", held.Drift * 1000, mm => mm < 1, "mm");
        Check("Rampa: não treme ao segurar de novo", held.WheelTravelRange, range => range < 0.001f, "m de curso das rodas");
    }

    private void CheckBraking()
    {
        var asphalt = Drive("Asfalto").UntilStop(ManeuverAt);
        var dirt = Drive("Terra").UntilStop(ManeuverAt);
        var gentle = Drive("Freio leve").UntilStop(ManeuverAt);

        CheckStaysOn("Asfalto", "asfalto");
        CheckStaysOn("Terra", "terra");
        Check("Frenagem: velocidade no asfalto", asphalt.First.Speed, s => Math.Abs(s - BrakingEntrySpeed) < 0.5f, "m/s");
        Check("Frenagem: diferença de velocidade na terra", dirt.First.Speed - asphalt.First.Speed, d => Math.Abs(d) < 0.1f, "m/s");
        Check("Frenagem: para no asfalto", Drive("Asfalto").Samples[^1].Speed, s => s < 0.01f, "m/s");
        Check("Frenagem: para na terra", Drive("Terra").Samples[^1].Speed, s => s < 0.01f, "m/s");
        Check("Frenagem: distância no asfalto", asphalt.Drift, d => d > 0, "m");
        Check("Frenagem: distância na terra", dirt.Drift, d => d > asphalt.Drift * 1.2f, "m, contra asfalto");

        Check("Freio total: rodas travadas em movimento", LockedWheels(asphalt), count => count == 4, "rodas");
        Check("Freio leve: rodas travadas em movimento", LockedWheels(gentle), count => count == 0, "rodas");

        var asphaltSpin = Drive("Asfalto").Between(1, 6).TopWheelspin;
        Check("Aceleração total: patinação no asfalto", asphaltSpin, s => s < 1, "m/s");
        Check("Aceleração total: patinação na terra", Drive("Terra").Between(1, 6).TopWheelspin, s => s > asphaltSpin + 1, "m/s");
    }

    private void CheckCurve()
    {
        var moderate = Drive("Curva moderada");
        var excessive = Drive("Curva excessiva");
        var entry = excessive.Samples.First(s => CurveLine.ProgressAt(s.Position) > 0);

        Check("Curva moderada: conclui a curva", CurveLine.ProgressAt(moderate.Samples[^1].Position), p => p > 45, "m");
        Check("Curva moderada: distância do centro da via", moderate.Samples.Max(s => CurveLine.DistanceFromCenter(s.Position)), d => d < 1, "m");
        Check("Curva moderada: rodas sempre na via", moderate.Samples.Count(s => s.Time > 1 && !s.IsOnRoad), count => count == 0, "quadros fora");
        Check("Curva excessiva: velocidade de entrada", entry.Speed, s => s > ExcessiveCurveSpeed - 1, "m/s");
        Check("Curva excessiva: sai da via", excessive.Samples.Count(s => s.HasLeftRoad), count => count > 0, "quadros fora");

        // Measured only while still on asphalt, so the grass has no part in it.
        var moderateTurn = TurnObtained(moderate);
        Check("Curva moderada: vira o que o volante pede", moderateTurn, ratio => ratio > 0.8f, "do pedido");
        Check("Curva excessiva: escorrega ainda no asfalto", TurnObtained(excessive), ratio => ratio < moderateTurn * 0.7f, "do pedido");
    }

    private void CheckCombinedGrip()
    {
        var free = Drive("Curva livre").Between(ManeuverAt + 0.3f, ManeuverAt + 0.9f);
        var braking = Drive("Curva freando").Between(ManeuverAt + 0.3f, ManeuverAt + 0.9f);
        CheckStaysOn("Curva livre", "asfalto");
        CheckStaysOn("Curva freando", "asfalto");
        Check("Curva freando: diferença de velocidade ao começar a frear",
            Drive("Curva freando").Between(ManeuverAt, EndsAt).First.Speed - Drive("Curva livre").Between(ManeuverAt, EndsAt).First.Speed,
            d => Math.Abs(d) < 0.01f, "m/s");
        Check("Curva sem freio: curvatura do trajeto", free.PathCurvature, c => c > 0.02f, "rad/m");
        Check("Curva freando: curvatura do trajeto", braking.PathCurvature, c => c < free.PathCurvature * 0.5f, "rad/m");
    }

    private void CheckLowSpeed()
    {
        var drive = Drive("Baixa velocidade");
        var cruise = drive.Between(6, ManeuverAt);
        var stopped = drive.Between(15, EndsAt);
        Check("Baixa velocidade: oscilação da velocidade", cruise.TopSpeed - cruise.Samples.Min(s => s.Speed), range => range < 0.02f, "m/s");
        Check("Baixa velocidade: suspensão não treme", cruise.WheelTravelRange, range => range < 0.001f, "m de curso das rodas");
        Check("Baixa velocidade: faz a curva", cruise.PathCurvature, c => c > 0.05f, "rad/m");
        Check("Baixa velocidade: fica parado no plano sem freio", stopped.Drift * 1000, mm => mm < 1, "mm");
    }

    private void CheckNothingExplodes()
    {
        foreach (var drive in _drives)
        {
            var all = new Recording(drive.Samples);
            Check($"{drive.Name}: valores inválidos", all.Samples.Count(s => !s.IsFinite), count => count == 0, "quadros");
            Check($"{drive.Name}: velocidade máxima", all.TopSpeed, s => s < ExcessiveCurveSpeed + 1, "m/s");
            Check($"{drive.Name}: rotação máxima", all.TopSpin, s => s < 2.5f, "rad/s");
        }

        foreach (var name in new[] { "Volante no limite", "Curva sustentada", "Desvio brusco", "Curva excessiva", "Curva freando" })
        {
            var tilt = Drive(name).Between(1, EndsAt).MaxTiltDegreesFrom(Vector3.Up);
            Check($"{name}: escorrega sem tombar", tilt, degrees => degrees < 20, "graus de inclinação máxima");
        }
    }

    private void CheckStaysOn(string driveName, string surface) =>
        Check($"{driveName}: rodas fora do piso", Drive(driveName).Between(1, EndsAt).Samples
            .Count(s => s.Wheels.Any(w => w.Surface?.DisplayName != surface)), count => count == 0, "quadros");

    /// <summary>Wheels that stood still at some moment while the truck was clearly moving.</summary>
    private static int LockedWheels(Recording braking) => Enumerable.Range(0, 4)
        .Count(i => braking.Samples.Any(s => s.Speed > 3 && s.Wheels[i].TreadSpeed == 0));

    /// <summary>Curvature obtained in the curve over the one the front wheels point to. Falls when the tires slide.</summary>
    private static float TurnObtained(TestDrive drive) => drive.Samples
        .TakeWhile(s => !s.HasLeftRoad)
        .Where(s => CurveLine.IsInCurve(s.Position))
        .Average(s =>
        {
            var steerAngle = s.Steering * Mathf.DegToRad(drive.Truck.Spec.MaxSteerAngleDegrees);
            var wheelbase = drive.Truck.Wheels[^1].Position.Z - drive.Truck.Wheels[0].Position.Z;
            var asked = Mathf.Tan(steerAngle) / wheelbase;
            return -s.Spin.Y / s.Speed / asked;
        });

    private Transform3D Spot(string name) => GetNode<Marker3D>($"TestTrack/Spots/{name}").GlobalTransform;

    private Transform3D Pad(string name) => GetNode<Marker3D>($"{name}/Start").GlobalTransform;

    private TestDrive Drive(string name) => _drives.Single(d => d.Name == name);

    private void Launch(string name, Transform3D place, Func<TestDrive, TruckCommands> driver)
    {
        var truck = TruckScene.Instantiate<Truck>();
        truck.Transform = place.Translated(Vector3.Up * 0.5f);
        AddChild(truck);
        _drives.Add(new TestDrive(name, truck, driver));
    }

    private void Check(string name, float measured, Func<float, bool> isExpected, string unit)
    {
        var ok = isExpected(measured);
        _passed &= ok;
        GD.Print($"[{(ok ? "ok" : "FALHOU")}] {name}: {measured:0.####} {unit}");
    }
}
