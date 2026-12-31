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
    private const float DescentEndsAt = 16;
    private const float EndsAt = 22;
    private static readonly int[] PartialThrottles = [60, 75, 90];
    private const float DescentSpeed = 8;
    private const float LongDescentEndsAt = 44;
    private const float ColdStopAt = 14;
    private const float WarmStopAt = 37;
    private const float HotStopAt = 43;
    private const float ResumesAt = 100;
    private const float CooledStopAt = 110;
    private const float StopAndGoPeriod = 14;
    private const float StopAndGoEndsAt = SettledAt + 5 * StopAndGoPeriod;
    private const float LoadedAt = 5;
    private const float UnloadedAt = 13;
    /// <summary>A little below the 4.4 m of the ramp, as a full truck sits lower on its springs.</summary>
    private const float RampTop = 4.25f;

    /// <summary>Slow enough for a full truck, and one on dirt, to reach before the maneuver.</summary>
    private const float BrakingEntrySpeed = 10;
    private const float CornerEntrySpeed = 10;
    private const float ModerateCurveSpeed = 8;
    private const float ExcessiveCurveSpeed = 16;
    private const float WeaveSpeed = 14;
    private const float WeaveAt = 16;
    /// <summary>How long each turn lasts: around half a swing of the payload, as uneven as a player at the keyboard.</summary>
    private static readonly float[] WeaveTurnTimes = [0.7f, 1.5f, 1.3f, 1.6f, 1.4f, 1.7f, 1.4f];
    /// <summary>The same turns from quick to slow. Which of them tips the truck depends on the tuning.</summary>
    private static readonly int[] WeaveDurationPercents = [85, 100, 115, 130];
    private const float WeaveEndsAt = 36;

    [Export] public PackedScene TruckScene { get; set; } = null!;

    [Export] public Surface Asphalt { get; set; } = null!;
    [Export] public Surface Dirt { get; set; } = null!;

    private static readonly string[] TippingDrives = [.. WeaveDurationPercents.Select(WeaveName)];

    private readonly List<TestDrive> _drives = [];
    private bool _passed = true;

    public override void _Ready()
    {
        foreach (var spot in GetNode("TestTrack/Spots").GetChildren().Cast<Marker3D>())
            Launch(spot.Name, spot.GlobalTransform, _ => new(Brake: 1));

        Launch("Rampa solta e freia", Spot("Ramp"), d => new(Brake: d.Time is > ReleasedAt and < BrakedAgainAt ? 0 : 1));
        Launch("Sem tipo", Pad("UnmarkedPad"), _ => new(Brake: 1));

        Launch("Asfalto", Pad("AsphaltPad"), d => BrakeAtManeuver(d, 1));
        Launch("Terra", Pad("DirtPad"), d => BrakeAtManeuver(d, 1));
        Launch("Freio leve", Pad("AsphaltPad"), d => BrakeAtManeuver(d, 0.3f));

        Launch("Curva moderada", StraightStart, d => FollowCurve(d, ModerateCurveSpeed), endsAt: EndsAt + 4);
        Launch("Curva excessiva", StraightStart, d => FollowCurve(d, ExcessiveCurveSpeed));

        Launch("Curva livre", Pad("AsphaltPad"), d => Corner(d, brake: 0));
        Launch("Curva freando", Pad("AsphaltPad"), d => Corner(d, brake: 1));
        Launch("Volante no limite", Pad("AsphaltPad"), FullLock);
        Launch("Curva vazio", Pad("AsphaltPad"), d => Corner(d, brake: 0, ModerateCurveSpeed));
        Launch("Curva cheio", Pad("AsphaltPad"), d => Corner(d, brake: 0, ModerateCurveSpeed), full: true);

        // Moderate steering held with throttle, and a sudden reversal, load the outer tires more than full lock does.
        Launch("Curva sustentada", Pad("AsphaltPad"), HeldCurve);
        Launch("Desvio brusco", Pad("AsphaltPad"), SuddenSwerve);

        Launch("Baixa velocidade", Pad("AsphaltPad"), d => d.Time switch
        {
            < 2 => new(Brake: 1),
            < ManeuverAt => new(d.ThrottleFor(1), Steering: 0.5f),
            < 14 => new(Brake: 0.3f, Steering: 0.5f),
            _ => new(),
        });

        Launch("Subida em 1ª", Spot("Ramp"), d => ClimbRamp(d, gear: 1));
        Launch("Subida em 4ª", Spot("Ramp"), d => ClimbRamp(d, gear: 4));
        Launch("Subida automática", HillStart, d => ClimbHill(d, throttle: 1));
        foreach (var percent in PartialThrottles)
            Launch($"Subida automática a {percent}%", HillStart, d => ClimbHill(d, percent / 100f));
        foreach (var percent in PartialThrottles)
            Launch($"Subida automática cheio a {percent}%", HillStart, d => ClimbHill(d, percent / 100f), full: true);
        Launch("Subida automática na terra", Pad("DirtHill"), d => ClimbHill(d, throttle: 1));
        Launch("Descida automática", HillTop, d => new(Brake: d.Time < SettledAt || d.Time > DescentEndsAt ? 1 : 0));
        Launch("Descida em 1ª acelerando", HillTop, d => d.Time < SettledAt || d.Time > DescentEndsAt
            ? new(Brake: 1, ManualGear: 1) : new(Throttle: 1, ManualGear: 1));
        Launch(GearboxSwitch, Pad("AsphaltPad"), d => new(d.ThrottleFor(8), ManualGear: d.Time is > 8 and < 12 ? 2 : null));
        Launch("Descida em 1ª", HillTop, d => Descend(d, gear: 1));
        Launch("Descida em 4ª", HillTop, d => Descend(d, gear: 4));
        Launch("Marcha presa", Pad("AsphaltPad"), d => new(Throttle: 1, ManualGear: 2));
        Launch("Redução brusca", Pad("AsphaltPad"), d => d.Time < ManeuverAt
            ? new(d.ThrottleFor(BrakingEntrySpeed), ManualGear: d.Time < 4 ? 1 : d.Time < 7 ? 2 : 3)
            : new(ManualGear: 1));
        Launch("Cheio no plano", Spot("Flat"), _ => new(Brake: 1), full: true);
        Launch("Cheio na rampa", Spot("Ramp"), _ => new(Brake: 1), full: true);
        Launch("Carga e descarga", Spot("Flat"), d =>
        {
            d.Truck.PayloadKg = d.Time is > LoadedAt and < UnloadedAt ? d.Truck.Spec.PayloadCapacityKg : 0;
            return new(Brake: 1);
        });
        Launch("Asfalto cheio", Pad("AsphaltPad"), d => BrakeAtManeuver(d, 1), full: true);
        Launch("Subida em 1ª cheio", Spot("Ramp"), d => ClimbRamp(d, gear: 1), full: true);
        Launch("Subida automática cheio", HillStart, d => ClimbHill(d, throttle: 1), full: true);
        Launch("Velocidade constante cheio", Pad("AsphaltPad"), d => new(d.ThrottleFor(5)), full: true);
        Launch("Curva sustentada cheio", Pad("AsphaltPad"), HeldCurve, full: true);
        Launch("Volante no limite cheio", Pad("AsphaltPad"), FullLock, full: true);
        Launch("Desvio brusco cheio", Pad("AsphaltPad"), SuddenSwerve, full: true);
        Launch("Curva mantida cheio", Pad("AsphaltPad"), d => Weave(d, WeaveSpeed, changes: 0), full: true, endsAt: WeaveEndsAt);
        Launch("Troca de faixa cheio", Pad("AsphaltPad"), LaneChange, full: true, endsAt: WeaveEndsAt);
        Launch("Uma troca cheio", Pad("AsphaltPad"), d => Weave(d, WeaveSpeed, changes: 1), full: true, endsAt: WeaveEndsAt);
        foreach (var percent in WeaveDurationPercents)
            Launch(WeaveName(percent), Pad("AsphaltPad"), d => Weave(d, WeaveSpeed, duration: percent / 100f), full: true, endsAt: WeaveEndsAt);
        Launch("Trocas seguidas cheio devagar", Pad("AsphaltPad"), d => Weave(d, ModerateCurveSpeed), full: true, endsAt: WeaveEndsAt);
        Launch("Trocas seguidas vazio", Pad("AsphaltPad"), d => Weave(d, WeaveSpeed), endsAt: WeaveEndsAt);

        Launch(LongDescent, HillTop, d => DescendAt(d, gear: 4), full: true, endsAt: LongDescentEndsAt);
        Launch("Descida longa em 2ª", HillTop, d => DescendAt(d, gear: 2), full: true, endsAt: LongDescentEndsAt);
        // Collecting on a flat street: up to speed and back to a stop, over and over, with a full truck.
        Launch("Anda e para cheio", Pad("AsphaltPad"), d => d.Time < SettledAt || (d.Time - SettledAt) % StopAndGoPeriod > StopAndGoPeriod / 2
            ? new(Brake: 0.6f)
            : new(d.ThrottleFor(DescentSpeed)), full: true, endsAt: StopAndGoEndsAt);
        Launch("Parada com freio frio", HillTop, d => StopOnDescent(d, ColdStopAt), full: true, endsAt: ColdStopAt + 8);
        Launch("Parada com freio quente", HillTop, d => StopOnDescent(d, WarmStopAt), full: true, endsAt: WarmStopAt + 8);
        Launch("Parada com freio muito quente", HillTop, d => d.Time < ResumesAt
            ? StopOnDescent(d, HotStopAt)
            : StopOnDescent(d, CooledStopAt), full: true, endsAt: CooledStopAt + 8);

        Launch(Reversing, Pad("AsphaltPad"), d => d.Time < ReleasedAt
            ? new(d.ThrottleFor(5))
            : d.Time < 17 ? new(Throttle: d.Truck.ForwardSpeed > -2 ? 0.5f : 0, Brake: d.Truck.ForwardSpeed > 0.5f ? 0.5f : 0, Reverse: true)
            : new(Throttle: 0.5f, Brake: d.Truck.ForwardSpeed < -0.5f ? 0.5f : 0));

        AddDashboard();
        AddGame();
        LaunchControls();
        LaunchVillage();
        LaunchCollection();
        LaunchUnloading();
        LaunchCollisions();
    }

    public override void _PhysicsProcess(double delta)
    {
        // An exception here would only be logged and the run would never end, so it has to count as a failure.
        try
        {
            foreach (var drive in _drives) drive.Advance((float)delta);
            WatchDashboard();
            PlayGame((float)delta);
            if (_drives.Any(d => !d.HasEnded)) return;

            CheckGround();
            CheckParking();
            CheckRamp();
            CheckBraking();
            CheckCurve();
            CheckCombinedGrip();
            CheckLowSpeed();
            CheckEngine();
            CheckGearbox();
            CheckEngineSound();
            CheckPayload();
            CheckBrakeHeat();
            CheckControls();
            CheckChaseCamera();
            CheckRollover();
            CheckVillage();
            CheckCollection();
            CheckCollisions();
            CheckUnloading();
            CheckDashboard();
            CheckGame();
            CheckApprovedHandling();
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

    private static TruckCommands Corner(TestDrive drive, float brake, float speed = CornerEntrySpeed) => drive.Time < ManeuverAt
        ? new(drive.ThrottleFor(speed), Steering: drive.Time < ManeuverAt - 2 ? 0 : 0.2f)
        : new(Brake: brake, Steering: 0.2f);

    private static TruckCommands FullLock(TestDrive drive) => drive.Time < ManeuverAt
        ? new(drive.ThrottleFor(ExcessiveCurveSpeed))
        : new(Steering: 1);

    private static TruckCommands HeldCurve(TestDrive drive) =>
        new(drive.ThrottleFor(ExcessiveCurveSpeed), Steering: drive.Time < ManeuverAt ? 0 : 0.35f);

    private static TruckCommands SuddenSwerve(TestDrive drive) => new(
        drive.ThrottleFor(ExcessiveCurveSpeed),
        Steering: drive.Time < ManeuverAt ? 0 : drive.Time < ManeuverAt + 1.2f ? 0.35f : -0.35f);

    /// <summary>Firm, but nothing a driver would call abuse.</summary>
    private static TruckCommands LaneChange(TestDrive drive) => new(
        drive.ThrottleFor(WeaveSpeed),
        Steering: (drive.Time - WeaveAt) switch { >= 0 and < 1.5f => 0.15f, >= 1.5f and < 3 => -0.15f, _ => 0 });

    private static string WeaveName(int durationPercent) => $"Trocas seguidas cheio, trocas em {durationPercent}% do tempo";

    /// <summary>
    /// Full lock to one side and the other, as fast as the keyboard turns the wheel, then full brake.
    /// Past the given number of changes of direction, the last turn is just held.
    /// </summary>
    private static TruckCommands Weave(TestDrive drive, float speed, int changes = int.MaxValue, float duration = 1)
    {
        var turn = 0;
        for (var left = (drive.Time - WeaveAt) / duration; turn < WeaveTurnTimes.Length && left >= WeaveTurnTimes[turn]; turn++) left -= WeaveTurnTimes[turn];
        var hasFinished = turn == WeaveTurnTimes.Length;
        var target = drive.Time < WeaveAt || hasFinished ? 0 : Math.Min(turn, changes) % 2 == 0 ? 1 : -1;
        return new(
            hasFinished ? 0 : drive.ThrottleFor(speed),
            Brake: hasFinished ? 1 : 0,
            Steering: Mathf.MoveToward(drive.Truck.Commands.Steering, target, Driving.SteeringRate / Engine.PhysicsTicksPerSecond));
    }

    private static TruckCommands ClimbHill(TestDrive drive, float throttle) =>
        drive.Time < SettledAt ? new(Brake: 1) : new(throttle);

    private static TruckCommands ClimbRamp(TestDrive drive, int gear) => drive.Time < SettledAt || drive.Truck.GlobalPosition.Y > RampTop
        ? new(Brake: 1, ManualGear: gear)
        : new(Throttle: 1, ManualGear: gear);

    private static TruckCommands Descend(TestDrive drive, int gear) =>
        new(Brake: drive.Time < SettledAt || drive.Time > DescentEndsAt ? 1 : 0, ManualGear: gear);

    private static TruckCommands DescendAt(TestDrive drive, int gear) =>
        new(Brake: drive.Time < SettledAt ? 1 : drive.BrakeFor(DescentSpeed), ManualGear: gear);

    /// <summary>Stops well short of full brake. Near it, the tires are the limit and a slightly hot brake makes no difference.</summary>
    private static TruckCommands StopOnDescent(TestDrive drive, float stopAt) =>
        drive.Time < stopAt ? DescendAt(drive, gear: 4) : new(Brake: 0.6f, ManualGear: 4);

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
        foreach (var (spot, surface) in new[] { ("Flat", Asphalt), ("Curve", Asphalt), ("Ramp", Asphalt), ("Descent", Asphalt), ("Dirt", Dirt) }) CheckStaysOn(spot, surface);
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
        var weight = flat.Truck.Mass * (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        var flatSample = flat.Samples[^1];
        var sag = flatSample.RearSag;
        Check("Flat: rodas sustentam o peso", flatSample.Wheels.Sum(w => w.Load) / weight, ratio => Math.Abs(ratio - 1) < 0.02f, "do peso");
        Check("Flat: caminhão nivelado", sag, s => Math.Abs(s) < 0.005f, "m a mais atrás");
        Check("Ramp: traseira cede mais que no plano", Drive("Ramp").Samples[^1].RearSag - sag, s => s > 0.02f, "m");
    }

    private void CheckRamp()
    {
        var ramp = Drive("Rampa solta e freia");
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

        CheckStaysOn("Asfalto", Asphalt);
        CheckStaysOn("Terra", Dirt);
        Check("Frenagem: velocidade no asfalto", asphalt.First.Speed, s => Math.Abs(s - BrakingEntrySpeed) < 0.5f, "m/s");
        Check("Frenagem: diferença de velocidade na terra", dirt.First.Speed - asphalt.First.Speed, d => Math.Abs(d) < 0.1f, "m/s");
        Check("Frenagem: para no asfalto", Drive("Asfalto").Samples[^1].Speed, s => s < 0.01f, "m/s");
        Check("Frenagem: para na terra", Drive("Terra").Samples[^1].Speed, s => s < 0.01f, "m/s");
        Check("Frenagem: distância no asfalto", asphalt.Drift, d => d > 0, "m");
        Check("Frenagem: distância na terra", dirt.Drift, d => d > asphalt.Drift * 1.2f, "m, contra asfalto");

        foreach (var name in new[] { "Asfalto", "Terra", "Freio leve" })
            Check($"{name}: recuo depois de parar", Drive(name).Between(ManeuverAt, EndsAt).RollBack * 100, cm => cm < 3, "cm");

        Check("Freio total: rodas travadas em movimento", LockedWheels(asphalt), count => count >= 2, "rodas de 4");
        Check("Freio leve: rodas travadas em movimento", LockedWheels(gentle), count => count == 0, "rodas");

        // The trucks are dropped with the throttle open, so the wheels first have to lose the spin gained in the air.
        var asphaltSpin = Drive("Asfalto").Between(1.5f, 6).TopWheelspin;
        Check("Aceleração total: patinação no asfalto", asphaltSpin, s => s < 1, "m/s");
        Check("Aceleração total: patinação na terra", Drive("Terra").Between(1.5f, 6).TopWheelspin, s => s > asphaltSpin + 1, "m/s");
    }

    private void CheckCurve()
    {
        var moderate = Drive("Curva moderada");
        var excessive = Drive("Curva excessiva");
        var entry = excessive.Samples.First(s => CurveLine.ProgressAt(s.Position) > 0);

        Check("Curva moderada: conclui a curva", CurveLine.ProgressAt(moderate.Samples[^1].Position), p => p > 45, "m");
        Check("Curva moderada: distância do centro da via", moderate.Samples.Max(s => CurveLine.DistanceFromCenter(s.Position)), d => d < 1, "m");
        Check("Curva moderada: rodas sempre na via", moderate.Samples.Count(s => s.Time > 1 && !s.IsOnRoad), count => count == 0, "quadros fora");
        Check("Curva excessiva: velocidade de entrada", entry.Speed / ModerateCurveSpeed, r => r > 1.5f, "vezes a da moderada");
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
        CheckStaysOn("Curva livre", Asphalt);
        CheckStaysOn("Curva freando", Asphalt);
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

    private float MaxRpm => _drives[0].Truck.Spec.MaxRpm;

    private void CheckEngine()
    {
        var start = Spot("Ramp").Origin.Y;
        float Climbed(string name) => Drive(name).Between(SettledAt, EndsAt).Samples.Max(s => s.Position.Y) - start;
        Check("Subida em 1ª: chega ao topo da rampa", Climbed("Subida em 1ª"), m => m > RampTop - start, "m de altura");
        Check("Subida em 4ª: não sobe a mesma rampa", Climbed("Subida em 4ª"), m => m < 0.5f, "m de altura");

        var held = Drive("Marcha presa").Between(1, EndsAt);
        var strong = held.AccelerationBetweenRpm(1600, 2200);
        Check("Motor: aceleração na rotação de mais torque", strong, a => a > 0, "m/s²");
        Check("Motor: aceleração perto do limite de giro", held.AccelerationBetweenRpm(2900, 3200), a => a > 0 && a < strong * 0.9f, "m/s²");
        Check("Motor: rotação máxima", held.Samples.Max(s => s.EngineRpm), rpm => rpm > 3000 && rpm <= MaxRpm * 1.02f, "rpm");

        var low = Drive("Descida em 1ª").Between(DescentEndsAt - 4, DescentEndsAt);
        var high = Drive("Descida em 4ª").Between(DescentEndsAt - 4, DescentEndsAt);
        Check("Descida em 1ª: está descendo", low.Last.Speed, s => s > 1, "m/s");
        Check("Descida em 1ª: freio-motor segura a velocidade", low.Last.Speed - low.First.Speed, d => Math.Abs(d) < 0.2f, "m/s a mais em 4 s");
        Check("Descida em 4ª: continua ganhando velocidade", high.Last.Speed - high.First.Speed, d => d > 1, "m/s a mais em 4 s");
        Check("Descida em 4ª: velocidade final contra a 1ª", high.Last.Speed / low.Last.Speed, ratio => ratio > 2, "vezes");
    }

    private void CheckGearbox()
    {
        foreach (var name in PartialThrottles.SelectMany(p => new[] { $"Subida automática a {p}%", $"Subida automática cheio a {p}%" }).Append("Subida automática na terra"))
        {
            var climbing = Drive(name).Between(SettledAt, EndsAt);
            Check($"{name}: reduções", climbing.Shifts.Count(s => s.To < s.From), count => count == 0, "trocas");
            Check($"{name}: está subindo", climbing.Last.ForwardSpeed, s => s > 1, "m/s");
        }
        foreach (var name in new[] { "Descida automática", "Descida em 1ª acelerando" })
            Check($"{name}: rotação máxima", Drive(name).Between(SettledAt, DescentEndsAt).Samples.Max(s => s.EngineRpm), rpm => rpm <= MaxRpm * 1.05f, "rpm");
        Check("Troca de câmbio: manual segura a marcha pedida", Drive(GearboxSwitch).Between(9, 12).Samples.Count(s => s.Gear != 2), count => count == 0, "quadros fora da 2ª");
        Check("Troca de câmbio: automático volta a escolher", Drive(GearboxSwitch).Between(14, EndsAt).Last.Gear, gear => gear >= 3, "ª marcha");
        var flat = Drive("Asfalto").Between(0, ManeuverAt);
        Check("Automático: marcha na velocidade de cruzeiro", flat.Last.Gear, gear => gear >= 3, "ª marcha");
        Check("Automático: reduções ao acelerar no plano", flat.Shifts.Count(s => s.To < s.From), count => count == 0, "trocas");
        var stop = Drive("Asfalto").Between(ManeuverAt, EndsAt);
        Check("Automático: marcha depois de parar", stop.Last.Gear, gear => gear == 1, "ª marcha");

        var climb = Drive("Subida automática").Between(SettledAt, EndsAt);
        // Going up to a gear that cannot hold this slope would lose speed until the next downshift.
        var climbEnd = Drive("Subida automática").Between(EndsAt - 4, EndsAt);
        Check("Subida automática: não perde velocidade", climbEnd.Last.ForwardSpeed - climbEnd.First.ForwardSpeed, d => d > -0.05f, "m/s a mais em 4 s");
        Check("Subida automática: reduções", climb.Shifts.Count(s => s.To < s.From), count => count == 0, "trocas");
        Check("Subida automática: velocidade final", climb.Last.ForwardSpeed, s => s > 6, "m/s");

        var held = Drive("Marcha presa").Between(1, EndsAt);
        Check("Manual: trocas não pedidas", held.Shifts.Count, count => count == 0, "trocas");
        var forced = Drive("Redução brusca").Between(ManeuverAt, EndsAt);
        Check("Redução brusca: rotação máxima", forced.Samples.Max(s => s.EngineRpm), rpm => rpm <= MaxRpm * 1.02f, "rpm");
        Check("Redução brusca: chega à 1ª", forced.Last.Gear, gear => gear == 1, "ª marcha");

        var reversing = Drive(Reversing);
        Check("Ré: marcha só engata quase parado", reversing.Samples.Where(s => s.Gear < 0).Max(s => s.ForwardSpeed), s => s < 1.5f, "m/s");
        Check("Ré: anda para trás", reversing.Between(15, 17).Last.ForwardSpeed, s => s < -1.5f, "m/s");
        Check("Ré: volta a andar para frente", reversing.Samples[^1].ForwardSpeed, s => s > 1, "m/s");
    }

    private void CheckEngineSound()
    {
        // A four-stroke engine with four cylinders fires twice per turn.
        foreach (var (rpm, firingRate) in new[] { (690, 23f), (1800, 60f), (3000, 100f) })
            Check($"Som a {rpm} rpm: tom", EngineAudio.Steady(rpm, load: 1).Pitch, hz => Math.Abs(hz / firingRate - 1) < 0.03f, "Hz");

        var pulling = EngineAudio.Steady(1800, load: 1);
        var coasting = EngineAudio.Steady(1800, load: 0);
        Check("Som: acelerando contra desacelerando", pulling.Loudness / coasting.Loudness, ratio => ratio > 1.5f, "vezes mais forte");
        Check("Som: desacelerando ainda se ouve", coasting.Loudness, l => l > 0.02f, "de volume");

        var drive = Drive("Subida automática").Between(SettledAt, EndsAt);
        var audio = EngineAudio.Of(drive.Samples);
        var shiftAt = drive.Shifts[0].Time - drive.First.Time;
        var before = audio.Slice(shiftAt - 0.4f, shiftAt);
        var after = audio.Slice(shiftAt + 0.6f, shiftAt + 1);
        Check("Som: volume durante a troca de marcha", audio.Slice(shiftAt + 0.15f, shiftAt + 0.35f).Loudness / before.Loudness, ratio => ratio < 0.7f, "do volume anterior");
        Check("Som: tom depois de subir a marcha", after.Pitch / before.Pitch, ratio => ratio < 0.75f, "do tom anterior");

        var steadyBend = EngineAudio.Steady(MaxRpm * 0.95f, load: 1).SharpestBend;
        Check("Som: sem estalos no trajeto todo", audio.SharpestBend / steadyBend, ratio => ratio < 1.3f, "da maior variação normal");
        // Quiet stretch with downshifts, where a click that the loud climb would hide stands out.
        var quiet = EngineAudio.Of(Drive("Redução brusca").Between(ManeuverAt + 0.3f, EndsAt).Samples);
        var quietBend = EngineAudio.Steady(MaxRpm, load: 0).SharpestBend;
        Check("Som: sem estalos ao reduzir marchas", quiet.SharpestBend / quietBend, ratio => ratio < 1.3f, "da maior variação normal");

        var limited = Drive("Marcha presa").Between(EndsAt - 2, EndsAt);
        Check("Som: acelerando no limite de giro contra desacelerando", EngineAudio.Of(limited.Samples).Loudness / EngineAudio.Steady(limited.Last.EngineRpm, load: 0).Loudness,
            ratio => ratio > 1.5f, "vezes mais forte");
        Check("Som: pico sem distorcer", audio.Peak, peak => peak is > 0.1f and < 1, "da escala");
    }

    private void CheckPayload()
    {
        var empty = Drive("Flat").Between(SettledAt, EndsAt).Last;
        var full = Drive("Cheio no plano").Between(SettledAt, EndsAt);
        var ratio = full.Last.Wheels.Sum(w => w.Load) / empty.Wheels.Sum(w => w.Load);
        var spec = Drive("Flat").Truck.Spec;
        Check("Cheio: peso sobre as rodas", ratio / ((spec.MassKg + spec.PayloadCapacityKg) / spec.MassKg), r => Math.Abs(r - 1) < 0.02f, "do esperado");
        Check("Cheio: suspensão cede a mais", full.Last.Wheels.Average(w => w.Compression) - empty.Wheels.Average(w => w.Compression), m => m > 0.05f, "m");
        Check("Cheio: traseira cede mais que a frente", full.Last.RearSag, sag => sag > 0.02f, "m a mais atrás");
        foreach (var name in new[] { "Cheio no plano", "Cheio na rampa" })
        {
            // The same dampers take longer to calm a heavier truck after the drop.
            var parked = Drive(name).Between(SettledAt + 2, EndsAt);
            Check($"{name}: não desliza", parked.Drift * 1000, mm => mm < 1, "mm");
            Check($"{name}: não treme", parked.WheelTravelRange, range => range < 0.001f, "m de curso das rodas");
        }

        var change = Drive("Carga e descarga").Between(LoadedAt - 1, EndsAt);
        var loaded = Drive("Carga e descarga").Between(UnloadedAt - 1, UnloadedAt).Last;
        Check("Carga e descarga: baixa ao carregar", change.First.Position.Y - loaded.Position.Y, m => m > 0.05f, "m");
        Check("Carga e descarga: volta à altura vazia", Math.Abs(change.Last.Position.Y - change.First.Position.Y) * 1000, mm => mm < 2, "mm de diferença");
        Check("Carga e descarga: não salta", change.Samples.Max(s => Math.Abs(s.Velocity.Y)), v => v < 0.35f, "m/s na vertical");
        Check("Carga e descarga: rodas no chão", change.Samples.Min(s => s.Wheels.Min(w => w.Load)) / change.First.Wheels.Min(w => w.Load), r => r > 0.8f, "da carga parada vazia");
        Check("Carga e descarga: não sai do lugar", change.Drift * 1000, mm => mm < 20, "mm");

        var emptyStop = Drive("Asfalto").UntilStop(ManeuverAt);
        var fullStop = Drive("Asfalto cheio").UntilStop(ManeuverAt);
        Check("Asfalto cheio: diferença de velocidade", fullStop.First.Speed - emptyStop.First.Speed, d => Math.Abs(d) < 0.1f, "m/s");
        Check("Asfalto cheio: distância de frenagem", fullStop.Drift / emptyStop.Drift, r => r > 1.1f, "vezes a do vazio");

        var climb = Drive("Subida em 1ª cheio").Between(SettledAt, EndsAt);
        Check("Subida em 1ª cheio: chega ao topo da rampa", climb.Samples.Max(s => s.Position.Y), y => y > RampTop, "m de altura");
        var hill = Drive("Subida automática cheio").Between(SettledAt, EndsAt);
        Check("Subida automática cheio: velocidade contra vazio", hill.Last.ForwardSpeed / Drive("Subida automática").Between(SettledAt, EndsAt).Last.ForwardSpeed, r => r is > 0.2f and < 0.9f, "vezes");
        Check("Subida automática cheio: reduções", hill.Shifts.Count(s => s.To < s.From), count => count == 0, "trocas");

        // The same steady curve, a while after the steering has settled.
        var emptyCurve = Drive("Curva vazio").Between(ManeuverAt - 1, ManeuverAt);
        var fullCurve = Drive("Curva cheio").Between(ManeuverAt - 1, ManeuverAt);
        Check("Curva cheio: diferença de velocidade", fullCurve.Last.Speed - emptyCurve.Last.Speed, d => Math.Abs(d) < 0.2f, "m/s");
        Check("Curva cheio: inclina mais", fullCurve.Last.RollDegrees / emptyCurve.Last.RollDegrees, r => r > 1.1f, "vezes a do vazio");

        var grippingTurn = SteeringObtained(Drive("Curva cheio").Truck, fullCurve.Last);
        foreach (var name in new[] { "Curva sustentada cheio", "Volante no limite cheio" })
        {
            var curve = Drive(name).Between(ManeuverAt, EndsAt);
            Check($"{name}: tempo com um lado no ar", curve.SecondsOnTwoWheels, s => s < 0.2f, "s");
            Check($"{name}: escorrega para fora da curva", curve.Samples.Skip(30).Take(90).Min(s => SteeringObtained(Drive(name).Truck, s)), ratio => ratio < grippingTurn * 0.85f, $"do pedido no pior momento, contra {grippingTurn:0.##} sem escorregar");
        }

        var steady = Drive("Velocidade constante cheio").Between(ManeuverAt, EndsAt);
        Check("Velocidade constante cheio: vibração das rodas", steady.TreadFlutter, v => v < 0.02f, "m/s entre quadros");
    }

    private void CheckBrakeHeat()
    {
        var high = Drive(LongDescent);
        var low = Drive("Descida longa em 2ª");
        var fadeStartsAt = high.Truck.Spec.BrakeFadeStartC;
        foreach (var drive in new[] { high, low })
            Check($"{drive.Name}: velocidade mantida", drive.Between(20, LongDescentEndsAt).Samples.Average(s => s.ForwardSpeed) / DescentSpeed, r => Math.Abs(r - 1) < 0.25f, "vezes a pedida");
        Check("Descida longa em 4ª: freio passa do limite", high.Between(0, LongDescentEndsAt).HottestBrakeC, c => c > fadeStartsAt, "°C");
        Check("Descida longa em 2ª: freio-motor poupa os freios", low.Between(0, LongDescentEndsAt).HottestBrakeC, c => c < fadeStartsAt * 0.5f, "°C");

        var collecting = Drive("Anda e para cheio").Between(0, StopAndGoEndsAt);
        Check("Anda e para cheio: velocidade entre paradas", collecting.TopSpeed, s => s > DescentSpeed - 1, "m/s");
        Check("Anda e para cheio: freio não passa do limite", collecting.HottestBrakeC, c => c > 40 && c < fadeStartsAt, "°C");

        var engineOnly = Drive("Descida em 1ª").Between(0, DescentEndsAt);
        Check("Descida em 1ª: freio-motor não aquece os freios", engineOnly.HottestBrakeC - engineOnly.First.Wheels[0].BrakeTemperatureC, c => c < 1, "°C a mais");

        var cold = Drive("Parada com freio frio").UntilStop(ColdStopAt);
        var warm = Drive("Parada com freio quente").UntilStop(WarmStopAt);
        var hotDrive = Drive("Parada com freio muito quente");
        var hot = hotDrive.UntilStop(HotStopAt);
        var cooled = hotDrive.UntilStop(CooledStopAt);
        var coldTemperature = cold.First.Wheels.Max(w => w.BrakeTemperatureC);
        foreach (var (name, stop, isHot) in new[] { ("frio", cold, false), ("quente", warm, true), ("muito quente", hot, true), ("esfriado", cooled, false) })
        {
            Check($"Parada com freio {name}: velocidade inicial", stop.First.ForwardSpeed, s => Math.Abs(s - DescentSpeed) < 0.6f, "m/s");
            Check($"Parada com freio {name}: velocidade no fim", stop.Last.Speed, s => s < 0.3f, "m/s");
            Check($"Parada com freio {name}: temperatura inicial", stop.First.Wheels.Max(w => w.BrakeTemperatureC),
                c => isHot ? c > coldTemperature + 50 : c < fadeStartsAt * 0.7f, "°C");
        }
        Check("Parada com freio quente: distância", warm.Drift / cold.Drift, r => r > 1.05f, "vezes a do frio");
        Check("Parada com freio muito quente: distância", hot.Drift / warm.Drift, r => r > 1.05f, "vezes a do quente");
        Check("Parada depois de esfriar: distância", cooled.Drift / cold.Drift, r => Math.Abs(r - 1) < 0.05f, "vezes a do frio");

        var parked = hotDrive.Between(HotStopAt + 10, ResumesAt - 1);
        Check("Freio esfriando: temperatura perdida parado", parked.First.Wheels[0].BrakeTemperatureC - parked.Last.Wheels[0].BrakeTemperatureC, c => c > 50, "°C");
        Check("Freio esfriando: caminhão não desliza", parked.Drift * 1000, mm => mm < 5, "mm");
    }

    private string[] TippedDrives => [.. WeaveDurationPercents.Select(WeaveName)
        .Where(name => Drive(name).Between(WeaveAt - 1, WeaveEndsAt).MaxTiltDegreesFrom(Vector3.Up) > 60)];

    private void CheckRollover()
    {
        Recording Weaving(string name) => Drive(name).Between(WeaveAt - 1, WeaveEndsAt);
        float Tilt(string name) => Weaving(name).MaxTiltDegreesFrom(Vector3.Up);
        var tipped = TippedDrives;

        foreach (var name in new[] { "Curva mantida cheio", "Uma troca cheio", "Trocas seguidas cheio devagar", "Trocas seguidas vazio" })
            Check($"{name}: não tomba", Tilt(name), degrees => degrees < 20, "graus de inclinação máxima");

        var settled = Drive("Troca de faixa cheio").Between(WeaveAt + 7, WeaveAt + 9);
        Check("Troca de faixa cheio: não continua balançando", settled.MaxTiltDegreesFrom(Vector3.Up), degrees => degrees < 1.5f, "graus de inclinação 4 s depois");

        Check("Trocas seguidas cheio: tomba", tipped.Length, count => count > 0, $"de {WeaveDurationPercents.Length} ritmos");
        foreach (var name in tipped)
        {
            var weave = Weaving(name);
            // The origin is at ground level, so on its roof the truck has it at about 2.5 m.
            Check($"{name}: não salta", weave.Samples.Max(s => s.Position.Y) - weave.First.Position.Y, m => m < 3.2f, "m para cima");
            Check($"{name}: para depois de tombar", weave.Last.Speed, s => s < 0.5f, "m/s");
        }
    }

    /// <summary>
    /// The handling the player approved, as numbers. A failure here means the truck drives differently, not that it is
    /// broken: change a value only when the new handling was tried and approved.
    /// </summary>
    private void CheckApprovedHandling()
    {
        void Approved(string name, float measured, float approved, string unit) =>
            Check($"Direção aprovada, {name}", measured, m => Math.Abs(m / approved - 1) < 0.1f, $"{unit}, aprovado {approved}");

        float Stop(string drive) => Drive(drive).UntilStop(ManeuverAt).Drift;
        Approved("frenagem vazio", Stop("Asfalto"), 7.7f, "m");
        Approved("frenagem cheio", Stop("Asfalto cheio"), 10.7f, "m");
        Approved("frenagem na terra", Stop("Terra"), 11.6f, "m");

        Sample Turning(string drive) => Drive(drive).Between(ManeuverAt - 1, ManeuverAt).Last;
        Approved("inclinação na curva vazio", Turning("Curva vazio").RollDegrees, 3.64f, "graus");
        Approved("inclinação na curva cheio", Turning("Curva cheio").RollDegrees, 5.13f, "graus");
        Approved("curva com o mesmo volante", Drive("Curva vazio").Between(ManeuverAt - 1, ManeuverAt).PathCurvature, 0.0364f, "rad/m");

        Approved("subida vazio", Drive("Subida automática").Between(SettledAt, EndsAt).Last.ForwardSpeed, 8.5f, "m/s");
        Approved("subida cheio", Drive("Subida automática cheio").Between(SettledAt, EndsAt).Last.ForwardSpeed, 4.73f, "m/s");

        Approved("freio na descida em 4ª", Drive(LongDescent).Between(0, LongDescentEndsAt).HottestBrakeC, 260, "°C");
        Approved("freio no anda e para", Drive("Anda e para cheio").Between(0, StopAndGoEndsAt).HottestBrakeC, 132, "°C");
    }

    private void CheckNothingExplodes()
    {
        foreach (var drive in _drives)
        {
            var all = new Recording(drive.Samples);
            Check($"{drive.Name}: valores inválidos", all.Samples.Count(s => !s.IsFinite), count => count == 0, "quadros");
            Check($"{drive.Name}: velocidade máxima", all.TopSpeed, s => s < ExcessiveCurveSpeed + 1, "m/s");
            // Falling on its side is quicker than anything a truck does on its wheels.
            Check($"{drive.Name}: rotação máxima", all.TopSpin, s => s < (TippingDrives.Contains(drive.Name) ? 6 : 2.5f), "rad/s");
        }

        foreach (var name in new[] { "Volante no limite", "Curva sustentada", "Desvio brusco", "Curva excessiva", "Curva freando",
            "Curva sustentada cheio", "Volante no limite cheio", "Desvio brusco cheio" })
        {
            Check($"{name}: velocidade alcançada", Drive(name).Between(1, EndsAt).TopSpeed, s => s > CornerEntrySpeed - 0.5f, "m/s");
            var tilt = Drive(name).Between(1, EndsAt).MaxTiltDegreesFrom(Vector3.Up);
            Check($"{name}: escorrega sem tombar", tilt, degrees => degrees < 20, "graus de inclinação máxima");
        }
    }

    private void CheckStaysOn(string driveName, Surface surface) =>
        Check($"{driveName}: rodas fora do piso", Drive(driveName).Between(1, EndsAt).Samples
            .Count(s => s.Wheels.Any(w => w.Surface != surface)), count => count == 0, "quadros");

    /// <summary>Wheels that stood still at some moment while the truck was clearly moving.</summary>
    private static int LockedWheels(Recording braking) => Enumerable.Range(0, 4)
        .Count(i => braking.Samples.Any(s => s.Speed > 3 && s.Wheels[i].TreadSpeed == 0));

    /// <summary>Curvature obtained in the curve over the one the front wheels point to. Falls when the tires slide.</summary>
    private static float TurnObtained(TestDrive drive) => drive.Samples
        .TakeWhile(s => !s.HasLeftRoad)
        .Where(s => CurveLine.IsInCurve(s.Position))
        .Average(s => SteeringObtained(drive.Truck, s));

    private static float SteeringObtained(Truck truck, Sample sample)
    {
        var steerAngle = sample.Steering * Mathf.DegToRad(truck.Spec.MaxSteerAngleDegrees);
        var wheelbase = truck.Wheels[^1].Position.Z - truck.Wheels[0].Position.Z;
        return -sample.Spin.Y / sample.Speed / (Mathf.Tan(steerAngle) / wheelbase);
    }

    private Transform3D Spot(string name) => GetNode<Marker3D>($"TestTrack/Spots/{name}").GlobalTransform;

    /// <summary>Far end of the straight, so the truck has road to gain speed before the curve.</summary>
    private Transform3D StraightStart => Spot("Flat").Translated(Vector3.Back * 15);

    private Transform3D HillStart => GetNode<Marker3D>("TestTrack/Hill/Start").GlobalTransform;

    private Transform3D HillTop => Spot("Descent");

    private Transform3D Pad(string name) => GetNode<Marker3D>($"{name}/Start").GlobalTransform;

    private TestDrive Drive(string name) => _drives.Single(d => d.Name == name);

    private void Launch(string name, Transform3D place, Func<TestDrive, TruckCommands> driver, bool full = false, float endsAt = EndsAt)
    {
        var truck = TruckScene.Instantiate<Truck>();
        if (full) truck.PayloadKg = truck.Spec.PayloadCapacityKg;
        truck.Transform = place.Translated(Vector3.Up * 0.5f);
        AddChild(truck);
        truck.Collided += () => _collidedDrives.Add(name);
        _drives.Add(new TestDrive(name, truck, driver, endsAt));
    }

    private void Check(string name, float measured, Func<float, bool> isExpected, string unit)
    {
        var ok = isExpected(measured);
        _passed &= ok;
        GD.Print($"[{(ok ? "ok" : "FALHOU")}] {name}: {measured:0.####} {unit}");
    }
}
