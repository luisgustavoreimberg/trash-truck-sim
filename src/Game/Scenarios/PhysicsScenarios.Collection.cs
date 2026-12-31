using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Scenarios of the arm and the compactor. Every truck has a shift and bins of its own, as all of them run at once.</summary>
public partial class PhysicsScenarios
{
    private const float ArmAt = SettledAt + 1;
    private const float RefusalEndsAt = ArmAt + 3;
    private const float PressTime = 0.1f;
    private static readonly TruckSpec CollectingTruck = GD.Load<TruckSpec>("res://Truck/SmallTruck.tres");
    private static readonly float ArmWorkTime = 2 * CollectingTruck.ArmLiftTime + CollectingTruck.BinEmptyingTime;
    /// <summary>By then the arm is folded again.</summary>
    private static readonly float ArmDoneAt = ArmAt + ArmWorkTime + 0.5f;
    private static readonly float CompactorAt = ArmDoneAt + 2;
    private static readonly float CompactedAt = CompactorAt + CollectingTruck.CompactionTime + 0.5f;
    private static readonly float CollectionEndsAt = CompactedAt + 2;
    private static readonly float RespawnRaisingAt = ArmAt + CollectingTruck.ArmLiftTime * 0.8f;
    private static readonly float RespawnLoweringAt = ArmAt + ArmWorkTime - CollectingTruck.ArmLiftTime * 0.6f;
    private static readonly float RespawnEndsAt = ArmAt + ArmWorkTime;
    /// <summary>From the middle of the truck to its arm, in m.</summary>
    private const float ArmAhead = 0.86f;
    /// <summary>After every other scenario fed with input events.</summary>
    private const float CollectionKeysFrom = 66;
    private const float CollectionKeysTo = 68;

    private const string OnTheMove = "Braço com o caminhão andando";
    private const string DrivenUp = "Do início até a primeira parada, dirigindo";
    private const string TurnedToBin = "Virado para uma lixeira à direita, ainda longe";
    private const string TestLoad = "Carga de teste durante a coleta";
    private const string OnSlope = "Rampa sem freio com o braço em movimento";
    private const float FirstWasteKg = 400;
    /// <summary>How close to the right edge of the road a player pulls over, from the middle of the truck, in m.</summary>
    private const float PulledOver = 2;

    private sealed record CollectionMoment(
        float Time, CollectionPhase Phase, float PayloadKg, float Mass, Transform3D[] Bins, float BladeTravel, float TailgateOpening,
        IReadOnlyList<PlacementProblem> Problems, string Notice,
        string Dashboard, double LoadFraction);

    /// <summary>A truck collecting its own bins, with every moment on record.</summary>
    private sealed class CollectionRun(Collector collector, Shift shift, Bin[] bins, Dashboard dashboard)
    {
        public Collector Collector => collector;
        public Shift Shift => shift;
        public Bin[] Bins => bins;
        public List<CollectionMoment> Moments { get; } = [];

        public CollectionMoment At(float time) => Moments.First(m => m.Time >= time);

        public void Step(float time, Truck truck, float delta)
        {
            collector.Step(delta);
            dashboard.ShowTruck(truck);
            dashboard.ShowShift(collector, truck);
            Moments.Add(new(time, collector.Phase, truck.PayloadKg, truck.Mass, [.. bins.Select(b => b.GlobalTransform)],
                truck.Compactor.BladeTravel, truck.Tailgate.Opening, collector.PlacementProblems, CollectionNotice.Describe(collector),
                dashboard.Text, dashboard.LoadFraction));
        }
    }

    private static readonly (string Name, float Side, float Ahead, float Angle, PlacementProblem Problem, string Hint)[] BadPlacements =
    [
        ("Lixeira 2 m à frente", 2.2f, 2, 0, PlacementProblem.TooFarBehind, "avance"),
        ("Lixeira 2 m atrás", 2.2f, -2, 0, PlacementProblem.TooFarAhead, "recue"),
        ("Lixeira encostada", 1.3f, 0, 0, PlacementProblem.TooClose, "afaste"),
        ("Lixeira longe do lado", 3.5f, 0, 0, PlacementProblem.TooFar, "chegue mais à direita"),
        ("Lixeira à esquerda", -2.2f, 0, 0, PlacementProblem.OnLeftSide, "fica à esquerda"),
        ("Lixeira do outro lado da via, ainda longe", -2.2f, 8, 180, PlacementProblem.OnLeftSide, "fica à esquerda"),
        ("Caminhão torto", 2.2f, 0, 20, PlacementProblem.Crooked, "endireite"),
        ("Caminhão torto para o outro lado", 2.2f, 0, -20, PlacementProblem.Crooked, "endireite"),
    ];

    private readonly Dictionary<string, CollectionRun> _collections = [];
    private int _testBins;

    private Bin[] VillageBins => [.. GetNode("Village/Bins").GetChildren().Cast<Bin>()];

    private void LaunchCollection()
    {
        LaunchCollector("Coleta completa", [PadBin(FirstWasteKg, 2.2f, 0.3f, angle: 5), PadBin(300, 2.5f, -0.45f)], d => new(Brake: 1,
            Arm: IsPressed(d, ArmAt) || IsPressed(d, ArmDoneAt + 1) || IsPressed(d, CompactedAt + 0.5f), Compactor: IsPressed(d, CompactorAt)), CollectionEndsAt);

        foreach (var (name, side, ahead, angle, _, _) in BadPlacements)
            LaunchCollector(name, [PadBin(FirstWasteKg, side, ahead, angle)], d => new(Brake: 1, Arm: IsPressed(d, ArmAt)), RefusalEndsAt);

        LaunchCollector(TurnedToBin, [PadBin(FirstWasteKg, -0.5f, 10, 15)], _ => new(Brake: 1), RefusalEndsAt);
        LaunchDriveUp();
        LaunchCollector(BehindBin, [PadBin(FirstWasteKg, 0.5f, -12)], _ => new(Brake: 1), RefusalEndsAt);

        CollectionRun loaded = null!;
        loaded = LaunchCollector(TestLoad, [PadBin(FirstWasteKg, 2.2f, 0)], d =>
        {
            loaded.Collector.TestLoadKg = d.Time < ArmAt ? null : d.Time < ArmDoneAt ? CollectingTruck.PayloadCapacityKg : d.Time < CompactorAt ? 0 : null;
            return new(Brake: 1, Arm: IsPressed(d, ArmAt));
        }, CompactedAt);

        CollectionRun rolling = null!;
        float? passingAt = null;
        rolling = LaunchCollector(OnTheMove, [PadBin(FirstWasteKg, 2.2f, 5)], d =>
        {
            if (d.Time < SettledAt) return new(Brake: 1);
            if (rolling.Collector.Placement.Ahead < 0.3f) passingAt ??= d.Time;
            // Tries while passing by, brakes, and tries again.
            if (passingAt is not { } at) return new(d.ThrottleFor(1));
            return d.Time < at + PressTime ? new(d.ThrottleFor(1), Arm: true) : new(Brake: 1, Arm: d.Time > at + 2);
        }, ManeuverAt + 4);

        foreach (var reverse in new[] { false, true })
            LaunchCollector(DrivingOffName(reverse), [PadBin(FirstWasteKg, 2.2f, 0)], d => d.Time < ArmAt + PressTime
                ? new(Brake: 1, Reverse: reverse, Arm: d.Time >= ArmAt)
                : new(Throttle: 1, Reverse: reverse), ArmDoneAt + 4);

        LaunchCollector(OnSlope, [BinBeside(Spot("Ramp"), FirstWasteKg, 2.2f, 0)], d => d.Time < ArmAt + PressTime
            ? new(Brake: 1, Arm: d.Time >= ArmAt)
            : new(), ArmDoneAt + 4, Spot("Ramp"));

        // The route goes on to a bin far away, but there is another within reach.
        LaunchCollector("Lixeira que não cabe", [PadBin(2000, 2.2f, 0), PadBin(600, 2.2f, 80), PadBin(501, 2.2f, 0.4f)], d => new(Brake: 1,
            Arm: IsPressed(d, ArmAt) || IsPressed(d, CompactedAt + 0.5f), Compactor: IsPressed(d, CompactorAt)), CollectionEndsAt);

        foreach (var bin in VillageBins)
            LaunchCollector(StopName(bin), [bin], d => new(Brake: 1, Arm: IsPressed(d, ArmAt)), RefusalEndsAt, PulledOverBy(bin));

        LaunchRespawn("Caminhão trocado com a lixeira cheia no ar", Pad("AsphaltPad"), PadBin(FirstWasteKg, 2.2f, 0),
            d => new(Brake: 1, Arm: IsPressed(d, ArmAt)), RespawnRaisingAt, RespawnEndsAt + 2);
        LaunchRespawn("Caminhão trocado com a lixeira vazia no ar", Pad("AsphaltPad"), PadBin(FirstWasteKg, 2.2f, 0),
            d => new(Brake: 1, Arm: IsPressed(d, ArmAt)), RespawnLoweringAt, RespawnEndsAt + 2);

        Launch("Teclas da coleta", Pad("AsphaltPad"), Replay(new(Driving),
        [
            .. Tap(CollectionKeysFrom, Key.F), .. Tap(CollectionKeysFrom + 0.4f, Key.G),
            .. Tap(CollectionKeysFrom + 0.8f, JoyButton.A), .. Tap(CollectionKeysFrom + 1.2f, JoyButton.DpadUp),
        ], until: CollectionKeysTo), endsAt: CollectionKeysTo + 1);
    }

    /// <summary>Pulls over beside the first bin of the route from where the shift starts, then collects it, with nothing but the player's commands.</summary>
    private void LaunchDriveUp()
    {
        var bin = (Bin)VillageBins[0].Duplicate();
        bin.Transform = VillageBins[0].GlobalTransform;
        AddChild(bin);
        var right = bin.Place.Basis.Z.Normalized();
        var heading = Vector3.Up.Cross(right);
        CollectionRun run = null!;
        float? brakingAt = null;
        run = LaunchCollector(DrivenUp, [bin], d =>
        {
            if (d.Time < SettledAt) return new(Brake: 1);
            var toGo = (bin.Place.Origin - d.Truck.GlobalPosition).Dot(heading) - ArmAhead;
            if (toGo < 0.6f) brakingAt ??= d.Time;
            if (brakingAt is { } at) return new(Brake: 1, Arm: IsPressed(d, at + 2), Compactor: run.Collector.Phase == CollectionPhase.AwaitingCompaction);
            var target = bin.Place.Origin - right * 2.2f + heading * (6 - toGo - ArmAhead);
            return new(d.ThrottleFor(3), d.BrakeFor(3), CurveLine.SteeringToward(d.Truck, Recording.Flat(target)));
        }, SettledAt + 16 + ArmWorkTime + CollectingTruck.CompactionTime, VillageSpot("Start"));
    }

    private static string DrivingOffName(bool reverse) => reverse ? "Ré a fundo com o braço em movimento" : "Acelerador a fundo com o braço em movimento";

    private static string StopName(Bin bin) => $"Parada {bin.Name}";

    private static bool IsPressed(TestDrive drive, float at) => drive.Time >= at && drive.Time < at + PressTime;

    /// <summary>A bin by the truck that starts on the asphalt pad, with its place seen from the arm.</summary>
    private Bin PadBin(float wasteKg, float side, float ahead, float angle = 0) =>
        BinBeside(Pad("AsphaltPad"), wasteKg, side, ahead, angle);

    private Bin BinBeside(Transform3D truckPlace, float wasteKg, float side, float ahead, float angle = 0)
    {
        var arm = truckPlace.TranslatedLocal(Vector3.Forward * ArmAhead);
        var bin = GD.Load<PackedScene>("res://Collection/Bin.tscn").Instantiate<Bin>();
        bin.WasteKg = wasteKg;
        bin.DisplayName = $"Teste {++_testBins}";
        bin.Transform = arm * new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2 + Mathf.DegToRad(angle)), new(side, 0, -ahead));
        AddChild(bin);
        return bin;
    }

    private CollectionRun LaunchCollector(string name, Bin[] bins, Func<TestDrive, TruckCommands> driver, float endsAt, Transform3D? place = null)
    {
        CollectionRun run = null!;
        Launch(name, place ?? Pad("AsphaltPad"), d =>
        {
            // Works on the commands of the tick before, as the new ones are only given afterwards.
            run.Step(d.Time, d.Truck, 1f / Engine.PhysicsTicksPerSecond);
            return driver(d);
        }, endsAt: endsAt);
        var truck = Drive(name).Truck;
        var shift = new Shift(new Route(bins.Select(b => b.Stop)), truck.Spec.PayloadCapacityKg, TestTerms);
        run = new(new Collector(shift, bins, UnloadingBay), shift, bins, _dashboard);
        run.Collector.Use(truck);
        return _collections[name] = run;
    }

    /// <summary>Another truck takes over in the middle of the work, as when the player drops the truck somewhere else.</summary>
    private CollectionRun LaunchRespawn(string name, Transform3D place, Bin bin, Func<TestDrive, TruckCommands> before, float at, float endsAt)
    {
        CollectionRun run = null!;
        var replaced = false;
        Launch($"{name}: o antigo", place, d =>
        {
            if (!replaced) run.Step(d.Time, d.Truck, 1f / Engine.PhysicsTicksPerSecond);
            return before(d);
        }, endsAt: at + 1);
        Launch(name, place, d =>
        {
            if (!replaced && d.Time >= at)
            {
                replaced = true;
                run.Collector.Use(d.Truck);
            }

            if (replaced) run.Step(d.Time, d.Truck, 1f / Engine.PhysicsTicksPerSecond);
            // Held since before the change: the new truck must not take them as pressed again.
            return new(Brake: 1, Arm: true, Compactor: true);
        }, endsAt: endsAt);
        var first = Drive($"{name}: o antigo").Truck;
        var shift = new Shift(new Route([bin.Stop]), first.Spec.PayloadCapacityKg, TestTerms);
        run = new(new Collector(shift, [bin], UnloadingBay), shift, [bin], _dashboard);
        run.Collector.Use(first);
        return _collections[name] = run;
    }

    /// <summary>
    /// Where a player would stop for the bin: beside it, in the direction of the lap, near the right edge of the road.
    /// Worked out from the road alone, so that it does not take the bin's distance for granted.
    /// </summary>
    private Transform3D PulledOverBy(Bin bin)
    {
        var place = Village.ToLocal(bin.GlobalPosition);
        var road = VillageRoads.MinBy(r => r.ClosestCenter(place).DistanceTo(place))!;
        var center = road.ClosestCenter(place);
        var progress = LapProgress(bin.GlobalPosition);
        var heading = VillageLapPath.SampleBaked(progress + 0.5f) - VillageLapPath.SampleBaked(progress - 0.5f);
        heading = new Vector3(heading.X, 0, heading.Z).Normalized();
        var right = heading.Cross(Vector3.Up);
        return Village.GlobalTransform * new Transform3D(Basis.LookingAt(heading), center + right * (road.Width / 2 - PulledOver) - heading * ArmAhead);
    }

    private void CheckCollection()
    {
        CheckFullCollection();
        CheckDriveUp();
        CheckTestLoad();
        CheckRefusedPlacements();
        CheckArmHoldsTruck();
        CheckBinThatDoesNotFit();
        CheckVillageStops();
        CheckRespawn();
        CheckCollectionKeys();
    }

    private static bool IsStill(CollectionRun run, int bin = 0) => run.Moments.All(m => m.Bins[bin].IsEqualApprox(run.Bins[bin].Place));

    private void CheckFullCollection()
    {
        const string Name = "Coleta completa";
        var run = _collections[Name];
        var truck = Drive(Name).Truck;
        var place = run.Bins[0].Place;

        var emptied = run.Moments.First(m => m.PayloadKg > 0);
        var tipped = emptied.Bins[0];
        Check($"{Name}: o aviso diz que a posição é válida", run.At(ArmAt).Notice.Contains("Posição válida") ? 1 : 0, ok => ok == 1, "sim");
        Check($"{Name}: o peso muda ao esvaziar ({emptied.Phase})", emptied.Phase == CollectionPhase.Emptying ? 1 : 0, ok => ok == 1, "sim");
        Check($"{Name}: inclinação da lixeira quando o peso muda", Mathf.RadToDeg(tipped.Basis.Y.AngleTo(Vector3.Up)), a => a > 120, "graus");
        var mouth = truck.ToLocal(tipped * new Vector3(0, 1, 0));
        Check($"{Name}: boca da lixeira dentro da abertura quando o peso muda", Math.Max(Math.Abs(mouth.X), Math.Abs(mouth.Z + ArmAhead) + 0.45f), m => m < 0.95f, "m do centro");
        Check($"{Name}: a lixeira sobe antes de o peso mudar", run.Moments.Where(m => m.PayloadKg == 0).Max(m => m.Bins[0].Origin.Y - place.Origin.Y), m => m > 1, "m");
        Check($"{Name}: peso muda uma vez", run.Moments.Zip(run.Moments.Skip(1)).Count(p => p.First.PayloadKg != p.Second.PayloadKg), c => c == 1, "vezes");

        var done = run.At(ArmDoneAt);
        Check($"{Name}: massa final menos a do núcleo", done.Mass - truck.Spec.MassKg - (float)run.Shift.PayloadKg, kg => Math.Abs(kg) < 0.1f, "kg");
        Check($"{Name}: carga no núcleo", (float)run.Shift.PayloadKg, kg => kg == FirstWasteKg, "kg");
        Check($"{Name}: lixeira de volta ao lugar", done.Bins[0].Origin.DistanceTo(place.Origin) + done.Bins[0].Basis.Y.AngleTo(place.Basis.Y), m => m < 0.001f, "m");
        // Between two ticks nothing jumps, not even when the truck sinks with the weight.
        Check($"{Name}: maior salto da lixeira", run.Moments.Zip(run.Moments.Skip(1)).Max(p => p.First.Bins[0].Origin.DistanceTo(p.Second.Bins[0].Origin)), m => m < 0.1f, "m por quadro");

        var waiting = run.Moments.Where(m => m.Time > ArmDoneAt && m.Time < CompactorAt).ToArray();
        Check($"{Name}: o braço espera o compactador", waiting.Count(m => m.Phase != CollectionPhase.AwaitingCompaction), c => c == 0, "quadros fora da espera");
        Check($"{Name}: o aviso pede o compactador", waiting.Count(m => !m.Notice.Contains("compactador")), c => c == 0, "quadros sem aviso");
        var stroke = run.Moments.Where(m => m.Time > CompactorAt && m.Time < CompactedAt).Select(m => m.BladeTravel).ToArray();
        Check($"{Name}: curso do compactador", stroke.Max() - stroke.Min(), m => m > 0.7f, "m");
        Check($"{Name}: o compactador volta ao lugar", stroke[^1] - done.BladeTravel, m => Math.Abs(m) < 0.001f, "m");
        Check($"{Name}: a segunda lixeira não se move antes de compactar", run.Moments.Where(m => m.Time < CompactedAt).Max(m => m.Bins[1].Origin.DistanceTo(run.Bins[1].Place.Origin)), m => m < 0.001f, "m");
        Check($"{Name}: depois de compactar o braço volta a funcionar", run.Moments[^1].Phase == CollectionPhase.Raising ? 1 : 0, ok => ok == 1, "sim");
    }

    private void CheckDriveUp()
    {
        var run = _collections[DrivenUp];
        var drive = Drive(DrivenUp);
        Check($"{DrivenUp}: distância percorrida", Recording.Flat(drive.Samples[^1].Position - drive.Samples[0].Position).Length(), m => m > 15, "m");
        Check($"{DrivenUp}: rodas fora da via", drive.Between(SettledAt, drive.Samples[^1].Time).Samples.Count(s => s.HasLeftRoad), c => c == 0, "quadros");
        Check($"{DrivenUp}: carga coletada", (float)run.Shift.PayloadKg, kg => kg == run.Bins[0].WasteKg, "kg");
        Check($"{DrivenUp}: ciclo concluído ({run.Moments[^1].Phase})", run.Moments[^1].Phase == CollectionPhase.Idle ? 1 : 0, ok => ok == 1, "sim");
    }

    private void CheckTestLoad()
    {
        var run = _collections[TestLoad];
        Check($"{TestLoad}: cheio", run.At(ArmDoneAt - 0.5f).PayloadKg, kg => kg == CollectingTruck.PayloadCapacityKg, "kg");
        Check($"{TestLoad}: vazio, mesmo depois de coletar", run.At(CompactorAt - 0.5f).PayloadKg, kg => kg == 0, "kg");
        Check($"{TestLoad}: de volta à carga do turno", run.Moments[^1].PayloadKg, kg => kg == FirstWasteKg, "kg");
        Check($"{TestLoad}: carga no núcleo", (float)run.Shift.PayloadKg, kg => kg == FirstWasteKg, "kg");
    }

    private void CheckRefusedPlacements()
    {
        var turned = _collections[TurnedToBin].At(ArmAt);
        Check($"{TurnedToBin}: o aviso manda avançar, sem dizer que está à esquerda", turned.Notice.Contains("avance") && !turned.Notice.Contains("fica à esquerda") ? 1 : 0, ok => ok == 1, "sim");

        foreach (var (name, _, _, _, problem, hint) in BadPlacements)
        {
            var run = _collections[name];
            var problems = run.At(ArmAt).Problems;
            Check($"{name}: é o único motivo da recusa", problems.Count == 1 && problems[0] == problem ? 1 : 0, ok => ok == 1, "sim");
            Check($"{name}: o aviso diz o que corrigir", run.At(ArmAt).Notice.Contains(hint) ? 1 : 0, ok => ok == 1, "sim");
            CheckArmStaysOff(name, run, run.Moments);
            Check($"{name}: massa", Drive(name).Truck.Mass - Drive(name).Truck.Spec.MassKg, kg => kg == 0, "kg a mais");
        }

        var rolling = _collections[OnTheMove];
        var attempt = Drive(OnTheMove).Samples.First(s => s.Commands.Arm);
        Check($"{OnTheMove}: velocidade na tentativa", attempt.Speed, s => s > 0.5f, "m/s");
        var reasons = rolling.At(attempt.Time).Problems;
        Check($"{OnTheMove}: é o único motivo da recusa", reasons.Count == 1 && reasons[0] == PlacementProblem.Moving ? 1 : 0, ok => ok == 1, "sim");
        CheckArmStaysOff(OnTheMove, rolling, [.. rolling.Moments.Where(m => m.Time < attempt.Time + 1.5f)]);
        Check($"{OnTheMove}: parado, o braço funciona", rolling.Moments[^1].Phase == CollectionPhase.Idle ? 0 : 1, ok => ok == 1, "sim");
    }

    private void CheckArmStaysOff(string name, CollectionRun run, IReadOnlyList<CollectionMoment> moments)
    {
        Check($"{name}: o braço não age", moments.Count(m => m.Phase != CollectionPhase.Idle || !m.Bins[0].IsEqualApprox(run.Bins[0].Place)), c => c == 0, "quadros em ação");
        Check($"{name}: o peso não muda", moments.Max(m => m.PayloadKg), kg => kg == 0, "kg");
    }

    private void CheckArmHoldsTruck()
    {
        foreach (var name in new[] { DrivingOffName(false), DrivingOffName(true), OnSlope })
        {
            var drive = Drive(name);
            var working = _collections[name].Moments.Where(m => m.Phase is CollectionPhase.Raising or CollectionPhase.Emptying or CollectionPhase.Lowering).ToArray();
            var held = drive.Between(working[0].Time + 0.2f, working[^1].Time).Samples;
            Check($"{name}: o braço trabalhou", held.Count / (float)Engine.PhysicsTicksPerSecond, s => s > ArmWorkTime - 1, "s");
            Check($"{name}: freio pedido", held.Max(s => s.Commands.Brake), b => b == 0, "do pedal");
            if (name != OnSlope) Check($"{name}: acelerador pedido", held.Min(s => s.Commands.Throttle), t => t == 1, "do pedal");
            Check($"{name}: não sai do lugar", held.Max(s => Recording.Flat(s.Position - held[0].Position).Length()), m => m < 0.05f, "m");
            Check($"{name}: o motor não força", held.Max(s => s.EngineLoad), l => l == 0, "de carga");
            Check($"{name}: depois sai", Recording.Flat(drive.Samples[^1].Position - held[^1].Position).Length(), m => m > 2, "m");
        }
    }

    private void CheckBinThatDoesNotFit()
    {
        const string Name = "Lixeira que não cabe";
        const string Warning = "próxima lixeira não cabe";
        var run = _collections[Name];
        Check($"{Name}: sem aviso enquanto cabe", run.Moments.Count(m => m.PayloadKg == 0 && m.Notice.Contains(Warning)), c => c == 0, "quadros com aviso");
        Check($"{Name}: aviso da próxima, mesmo longe", run.Moments.Count(m => m.PayloadKg > 0 && !m.Notice.Contains(Warning)), c => c == 0, "quadros sem aviso");

        var after = run.Moments.Where(m => m.Time > CompactedAt).ToArray();
        Check($"{Name}: aviso ao lado da outra", after.Count(m => !m.Notice.Contains("Esta lixeira não cabe")), c => c == 0, "quadros sem aviso");
        Check($"{Name}: posição válida para a outra", after.Max(m => m.Problems.Count), c => c == 0, "problemas");
        Check($"{Name}: o braço não funciona", after.Count(m => m.Phase != CollectionPhase.Idle), c => c == 0, "quadros em ação");
        Check($"{Name}: a outra lixeira não se move", IsStill(run, 2) ? 1 : 0, ok => ok == 1, "sim");
        Check($"{Name}: carga", after[^1].PayloadKg, kg => kg == 2000, "kg");
    }

    private void CheckVillageStops()
    {
        var bins = VillageBins;
        var capacity = Drive("Coleta completa").Truck.Spec.PayloadCapacityKg;
        Check("Paradas do vilarejo: lixo além da capacidade", bins.Sum(b => b.WasteKg) - capacity, kg => kg > 0, "kg");
        var progress = bins.Select(b => LapProgress(b.Place.Origin)).ToArray();
        Check("Paradas do vilarejo: na ordem da volta", progress.Zip(progress.Skip(1)).Min(p => p.Second - p.First), m => m > 10, "m entre paradas");
        foreach (var bin in bins)
        {
            var name = StopName(bin);
            var run = _collections[name];
            var parked = Drive(name).Samples.First(s => s.Time >= ArmAt);
            Check($"{name}: rodas na via", parked.Wheels.Count(w => w.Surface == Asphalt || w.Surface == Dirt), c => c == 4, "rodas");
            var problems = run.At(ArmAt).Problems;
            Check($"{name}: posição válida{string.Concat(problems.Select(p => $", {p}"))}", problems.Count, c => c == 0, "problemas");
            Check($"{name}: o braço funciona", run.Moments[^1].Phase == CollectionPhase.Raising ? 1 : 0, ok => ok == 1, "sim");
        }
    }

    private void CheckRespawn()
    {
        foreach (var (name, payload, phase) in new[]
        {
            ("Caminhão trocado com a lixeira cheia no ar", 0f, CollectionPhase.Idle),
            ("Caminhão trocado com a lixeira vazia no ar", FirstWasteKg, CollectionPhase.AwaitingCompaction),
        })
        {
            var run = _collections[name];
            var last = run.Moments[^1];
            Check($"{name}: estava no ar", run.Moments.Max(m => m.Bins[0].Origin.DistanceTo(run.Bins[0].Place.Origin)), m => m > 1, "m");
            Check($"{name}: a lixeira volta ao lugar", last.Bins[0].Origin.DistanceTo(run.Bins[0].Place.Origin), m => m < 0.001f, "m");
            Check($"{name}: carga do novo", last.Mass - Drive(name).Truck.Spec.MassKg, kg => Math.Abs(kg - payload) < 0.1f, "kg");
            Check($"{name}: carga no núcleo", (float)run.Shift.PayloadKg, kg => kg == payload, "kg");
            Check($"{name}: fase do novo ({last.Phase})", last.Phase == phase ? 1 : 0, ok => ok == 1, "sim");
        }
    }

    private void CheckCollectionKeys()
    {
        int Presses(Func<TruckCommands, bool> isPressed, float from)
        {
            var samples = Drive("Teclas da coleta").Between(from, from + 0.4f).Samples;
            return samples.Zip(samples.Skip(1)).Count(p => !isPressed(p.First.Commands) && isPressed(p.Second.Commands));
        }

        foreach (var (name, isPressed, from) in new (string, Func<TruckCommands, bool>, float)[]
        {
            ("F aciona o braço", c => c.Arm, CollectionKeysFrom), ("G aciona o compactador", c => c.Compactor, CollectionKeysFrom + 0.4f),
            ("botão A aciona o braço", c => c.Arm, CollectionKeysFrom + 0.8f), ("direcional para cima aciona o compactador", c => c.Compactor, CollectionKeysFrom + 1.2f),
        }) Check($"Teclas da coleta: {name}", Presses(isPressed, from), c => c == 1, "vez");
    }
}
