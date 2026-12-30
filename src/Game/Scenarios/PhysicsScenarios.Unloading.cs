using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

// Unloading at the plant: only backed into the bay, once for each load, and with the shift going on afterwards.
public partial class PhysicsScenarios
{
    private const float UnloadAt = SettledAt + 1;
    private const float UnloadedKg = 1200;
    private const string WholeTrip = "Coleta, descarga e retomada";
    private const string FromAvenue = "De ré da avenida até a vaga";
    private const string EndedWhileOpening = "Turno encerrado com a tampa abrindo";
    private const string BackingIn = "Descarga pedida em movimento";
    private const string EmptyInBay = "Na vaga sem carga do turno";
    private const string LooseInBay = "Na vaga com resíduo por compactar";
    private const string PullingAway = "Acelerador a fundo durante a descarga";
    private const string UnloadingTestLoad = "Descarga com carga de teste";

    private static readonly float UnloadingWorkTime = 2 * CollectingTruck.TailgateTime + CollectingTruck.UnloadingTime;

    /// <summary>Where the truck is as seen from the bay: metres to the right and ahead of its middle, and how far it is turned.</summary>
    private static readonly (string Name, float Right, float Ahead, float Angle, BayProblem Problem, string Hint)[] BadBayPlacements =
    [
        ("Vaga: caminhão à frente demais", 0, 1.5f, 0, BayProblem.TooFarAhead, "recue"),
        ("Vaga: caminhão recuado demais", 0, -1.5f, 0, BayProblem.TooFarBehind, "avance"),
        ("Vaga: caminhão à direita", 1.5f, 0, 0, BayProblem.TooFarRight, "à esquerda do caminhão"),
        ("Vaga: caminhão à esquerda", -1.5f, 0, 0, BayProblem.TooFarLeft, "à direita do caminhão"),
        ("Vaga: caminhão torto", 0, 0, 15, BayProblem.Crooked, "endireite"),
        ("Vaga: caminhão torto para o outro lado", 0, 0, -15, BayProblem.Crooked, "endireite"),
        ("Vaga: caminhão de frente para a usina", 0, 2, 180, BayProblem.FacingPlant, "entre de ré"),
    ];

    private Transform3D UnloadingBay => GetNode<Marker3D>("Village/PowerPlant/UnloadingBay").GlobalTransform;

    private Transform3D ByBay(float right, float ahead, float angle = 0) =>
        UnloadingBay * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(angle)), new(right, 0, -ahead));

    private void LaunchUnloading()
    {
        LaunchWholeTrip();
        LaunchFromAvenue();

        CollectionRun ended = null!;
        ended = LaunchLoaded(EndedWhileOpening, UnloadingBay, d =>
        {
            if (d.Time > UnloadAt + CollectingTruck.TailgateTime * 0.5f) ended.Shift.End();
            return new(Brake: 1, Compactor: IsPressed(d, UnloadAt));
        }, UnloadAt + UnloadingWorkTime);

        foreach (var (name, right, ahead, angle, _, _) in BadBayPlacements)
            LaunchLoaded(name, ByBay(right, ahead, angle), d => new(Brake: 1, Compactor: IsPressed(d, UnloadAt)), UnloadAt + 3);

        // Tries while backing through the bay, and again once stopped in it.
        float? passingAt = null;
        CollectionRun backing = null!;
        backing = LaunchLoaded(BackingIn, ByBay(0, 5), d =>
        {
            if (d.Time < SettledAt) return new(Brake: 1);
            if (backing.Collector.BayPlacement.Ahead > -0.6f) passingAt ??= d.Time;
            if (passingAt is not { } at) return BackUp(d, steering: 0);
            return d.Time < at + PressTime ? BackUp(d, steering: 0) with { Compactor = true } : new(Brake: 1, Compactor: d.Time > at + 2);
        }, SettledAt + 14);

        LaunchCollector(EmptyInBay, [PadBin(FirstWasteKg, 2.2f, 0)], d => new(Brake: 1, Compactor: IsPressed(d, UnloadAt)), UnloadAt + 3, UnloadingBay);

        LaunchCollector(LooseInBay, [BinBeside(UnloadingBay, FirstWasteKg, 2.2f, 0)], d => new(Brake: 1,
            Arm: IsPressed(d, ArmAt), Compactor: IsPressed(d, CompactorAt)), CompactedAt, UnloadingBay);

        LaunchLoaded(PullingAway, UnloadingBay, d => d.Time < UnloadAt + PressTime
            ? new(Brake: 1, Compactor: d.Time >= UnloadAt)
            : new(Throttle: 1), UnloadAt + UnloadingWorkTime + 4);

        LaunchLoaded(UnloadingTestLoad, UnloadingBay, d => new(Brake: 1, Compactor: IsPressed(d, UnloadAt)), UnloadAt + UnloadingWorkTime + 1)
            .Collector.TestLoadKg = CollectingTruck.PayloadCapacityKg;

        LaunchBayRespawn(RespawnInBay(hasFallen: false), UnloadAt + CollectingTruck.TailgateTime * 0.5f);
        LaunchBayRespawn(RespawnInBay(hasFallen: true), UnloadAt + CollectingTruck.TailgateTime + CollectingTruck.UnloadingTime * 0.5f);
    }

    /// <summary>
    /// The shift as the player lives it, with nothing but commands: a bin collected by the yard, another that does not fit, the way
    /// back into the bay, the unloading, and the other bin collected on the way out.
    /// </summary>
    private void LaunchWholeTrip()
    {
        var start = ByBay(1.5f, 13);
        Bin[] bins = [BinBeside(start, 2000, 2.2f, 0), BinBeside(ByBay(0, 17), 600, 2.2f, 0)];
        CollectionRun run = null!;
        float? parkedAt = null, stoppedAt = null;
        run = LaunchCollector(WholeTrip, bins, d =>
        {
            if (d.Time < CompactedAt) return new(Brake: 1, Arm: IsPressed(d, ArmAt), Compactor: IsPressed(d, CompactorAt));
            var place = run.Collector.BayPlacement;
            if (run.Shift.DeliveredKg == 0)
            {
                if (place.Ahead > -0.3f) parkedAt ??= d.Time;
                return parkedAt is { } at ? new(Brake: 1, Compactor: IsPressed(d, at + 1)) : BackUp(d, SteeringIntoBay(d.Truck));
            }

            var bin = run.Collector.Placement;
            if (run.Collector.NearbyBin == bins[1] && bin.Ahead < 0.6f) stoppedAt ??= d.Time;
            if (stoppedAt is { } from) return new(Brake: 1, Arm: IsPressed(d, from + 2), Compactor: run.Collector.Phase == CollectionPhase.AwaitingCompaction);
            return new(d.ThrottleFor(2), d.BrakeFor(2), CurveLine.SteeringToward(d.Truck, Recording.Flat(ByBay(0, 7 - place.Ahead).Origin)));
        }, CompactedAt + 32 + UnloadingWorkTime + ArmWorkTime + CollectingTruck.CompactionTime, start);
    }

    /// <summary>A truck with a load already collected and compacted.</summary>
    private CollectionRun LaunchLoaded(string name, Transform3D place, Func<TestDrive, TruckCommands> driver, float endsAt)
    {
        var run = LaunchCollector(name, [PadBin(UnloadedKg, 2.2f, 0), PadBin(FirstWasteKg, 2.2f, 0)], driver, endsAt, place);
        run.Shift.Collect(run.Bins[0].Stop);
        return run;
    }

    private static string RespawnInBay(bool hasFallen) =>
        hasFallen ? "Caminhão trocado com a carga caindo" : "Caminhão trocado com a tampa abrindo";

    private void LaunchBayRespawn(string name, float at)
    {
        var run = LaunchRespawn(name, UnloadingBay, PadBin(UnloadedKg, 2.2f, 0), d => new(Brake: 1, Compactor: IsPressed(d, UnloadAt)), at, at + 3);
        run.Shift.Collect(run.Bins[0].Stop);
    }

    /// <summary>Backs in from the avenue, across the yard, as a player who has just driven past it.</summary>
    private void LaunchFromAvenue()
    {
        CollectionRun run = null!;
        float? parkedAt = null;
        run = LaunchLoaded(FromAvenue, ByBay(-8, 27, 90), d =>
        {
            if (d.Time < SettledAt) return new(Brake: 1);
            if (run.Collector.BayPlacement is { Ahead: > -0.3f, AngleDegrees: < 45 }) parkedAt ??= d.Time;
            return parkedAt is { } at ? new(Brake: 1, Compactor: IsPressed(d, at + 1)) : BackUp(d, SteeringIntoBay(d.Truck));
        }, SettledAt + 30 + UnloadingWorkTime);
    }

    private static TruckCommands BackUp(TestDrive drive, float steering)
    {
        var speed = -drive.Truck.ForwardSpeed;
        return new(Mathf.Clamp((1.5f - speed) * 2, 0, 1), Mathf.Clamp(speed - 2, 0, 1), steering, Reverse: true);
    }

    /// <summary>Backing up, a truck turned to the right goes to the left, and steering to the right turns it to the left.</summary>
    private float SteeringIntoBay(Truck truck)
    {
        var place = UnloadingBay.AffineInverse() * truck.GlobalTransform;
        var turnedRight = Mathf.Atan2(place.Basis.Z.X, place.Basis.Z.Z) * -1;
        var wanted = Mathf.Clamp(place.Origin.X * 0.3f, -0.4f, 0.4f);
        return Mathf.Clamp((turnedRight - wanted) * 3, -1, 1);
    }

    private void CheckUnloading()
    {
        CheckWholeTrip();
        CheckRefusedUnloading();
        CheckUnloadingHoldsTruck();

        var avenue = _collections[FromAvenue];
        Check($"{FromAvenue}: entregue", (float)avenue.Shift.DeliveredKg, kg => kg == UnloadedKg, "kg");
        Check($"{FromAvenue}: rodas fora do piso", Drive(FromAvenue).Samples.Where(s => s.Time > SettledAt).Count(s => s.Wheels.Any(w => w.Surface != Asphalt)), c => c == 0, "quadros");

        var ended = _collections[EndedWhileOpening];
        Check($"{EndedWhileOpening}: a tampa abria", ended.Moments.Max(m => m.TailgateOpening), o => o > 0, "de abertura");
        Check($"{EndedWhileOpening}: a carga não cai", ended.Moments.Count(m => m.Phase == CollectionPhase.Unloading), c => c == 0, "quadros");
        Check($"{EndedWhileOpening}: a carga fica", (float)ended.Shift.PayloadKg, kg => kg == UnloadedKg, "kg");
        Check($"{EndedWhileOpening}: a tampa fecha", ended.Moments[^1].TailgateOpening, o => o == 0, "de abertura");
        Check($"{EndedWhileOpening}: o aviso não manda descarregar ({ended.Moments[^1].Notice})", ended.Moments[^1].Notice.Contains("O turno terminou") ? 1 : 0, ok => ok == 1, "sim");

        var tested = _collections[UnloadingTestLoad];
        Check($"{UnloadingTestLoad}: entrega só a do turno", (float)tested.Shift.DeliveredKg, kg => kg == UnloadedKg, "kg");
        Check($"{UnloadingTestLoad}: o caminhão continua com a de teste", tested.Moments[^1].PayloadKg, kg => kg == CollectingTruck.PayloadCapacityKg, "kg");

        foreach (var hasFallen in new[] { false, true })
        {
            var name = RespawnInBay(hasFallen);
            var run = _collections[name];
            Check($"{name}: entregue", (float)run.Shift.DeliveredKg, kg => kg == (hasFallen ? UnloadedKg : 0), "kg");
            Check($"{name}: carga do novo", run.Moments[^1].PayloadKg, kg => kg == (hasFallen ? 0 : UnloadedKg), "kg");
            // With the load gone there is nothing left to unload by mistake.
            if (!hasFallen) Check($"{name}: o novo não descarrega sozinho ({run.Moments[^1].Phase})", run.Moments[^1].Phase == CollectionPhase.Idle ? 1 : 0, ok => ok == 1, "sim");
            Check($"{name}: tampa do novo", run.Moments[^1].TailgateOpening, o => o == 0, "de abertura");
        }
    }

    private void CheckWholeTrip()
    {
        var run = _collections[WholeTrip];
        var drive = Drive(WholeTrip);
        Check($"{WholeTrip}: cheio, a segunda não cabe", run.At(CompactedAt - 0.2f).Notice.Contains("não cabe") ? 1 : 0, ok => ok == 1, "sim");
        Check($"{WholeTrip}: entregue no núcleo", (float)run.Shift.DeliveredKg, kg => kg == 2000, "kg");
        var work = run.Moments.Where(m => m.Phase is CollectionPhase.OpeningTailgate or CollectionPhase.Unloading or CollectionPhase.ClosingTailgate).ToArray();
        Check($"{WholeTrip}: duração da descarga", work.Length / (float)Engine.PhysicsTicksPerSecond, s => Math.Abs(s - UnloadingWorkTime) < 0.1f, "s");
        if (work.Length == 0) return;

        Check($"{WholeTrip}: tampa aberta enquanto a carga cai", work.Where(m => m.Phase == CollectionPhase.Unloading).Min(m => m.TailgateOpening), o => o == 1, "de abertura");
        Check($"{WholeTrip}: peso antes de a tampa abrir toda", work.Where(m => m.TailgateOpening < 1 && m.Phase == CollectionPhase.OpeningTailgate).Min(m => m.PayloadKg), kg => kg == 2000, "kg");
        Check($"{WholeTrip}: massa ao fim da descarga", work[^1].Mass - CollectingTruck.MassKg, kg => Math.Abs(kg) < 0.5f, "kg a mais");
        var after = run.At(work[^1].Time + 0.1f);
        Check($"{WholeTrip}: o aviso mostra o peso entregue ({after.Notice})", after.Notice.Contains("Entregue: 2000 kg") ? 1 : 0, ok => ok == 1, "sim");
        Check($"{WholeTrip}: tampa fechada depois", after.TailgateOpening, o => o == 0, "de abertura");
        Check($"{WholeTrip}: a segunda continua no lugar até a descarga", run.Moments.Where(m => m.Time <= work[^1].Time).Max(m => m.Bins[1].Origin.DistanceTo(run.Bins[1].Place.Origin)), m => m < 0.001f, "m");
        Check($"{WholeTrip}: carga da segunda", (float)run.Shift.PayloadKg, kg => kg == 600, "kg");
        Check($"{WholeTrip}: paradas pendentes", run.Shift.PendingStops.Count, c => c == 0, "paradas");
        Check($"{WholeTrip}: massa no fim", drive.Truck.Mass - CollectingTruck.MassKg, kg => Math.Abs(kg - 600) < 0.5f, "kg a mais");
        Check($"{WholeTrip}: o aviso da entrega some longe da vaga", run.Moments[^1].Notice.Contains("Entregue") ? 1 : 0, shown => shown == 0, "sim");
    }

    private void CheckRefusedUnloading()
    {
        foreach (var (name, _, _, _, problem, hint) in BadBayPlacements)
        {
            var run = _collections[name];
            var problems = run.Collector.BayProblems;
            Check($"{name}: é o único motivo da recusa", problems.Count == 1 && problems[0] == problem ? 1 : 0, ok => ok == 1, "sim");
            Check($"{name}: o aviso diz o que corrigir", run.At(UnloadAt).Notice.Contains(hint) ? 1 : 0, ok => ok == 1, "sim");
            CheckNothingUnloaded(name, run, run.Moments, UnloadedKg);
        }

        var backing = _collections[BackingIn];
        var attempt = Drive(BackingIn).Samples.First(s => s.Commands.Compactor);
        Check($"{BackingIn}: velocidade na tentativa", attempt.Speed, s => s > 0.5f, "m/s");
        CheckNothingUnloaded(BackingIn, backing, [.. backing.Moments.Where(m => m.Time < attempt.Time + 1.5f)], UnloadedKg, checksCore: false);
        Check($"{BackingIn}: parado, descarrega", (float)backing.Shift.DeliveredKg, kg => kg == UnloadedKg, "kg");

        var empty = _collections[EmptyInBay];
        CheckNothingUnloaded(EmptyInBay, empty, empty.Moments, 0);
        Check($"{EmptyInBay}: o aviso explica", empty.At(UnloadAt).Notice.Contains("não há carga") ? 1 : 0, ok => ok == 1, "sim");

        var loose = _collections[LooseInBay];
        Check($"{LooseInBay}: compacta antes", loose.Moments.Count(m => m.Phase == CollectionPhase.Compacting), c => c > 0, "quadros");
        CheckNothingUnloaded(LooseInBay, loose, [.. loose.Moments.Where(m => m.Time > ArmDoneAt)], FirstWasteKg);
        Check($"{LooseInBay}: depois pode descarregar", loose.Moments[^1].Notice.Contains("Posição válida. Descarregue") ? 1 : 0, ok => ok == 1, "sim");
    }

    private void CheckNothingUnloaded(string name, CollectionRun run, IReadOnlyList<CollectionMoment> moments, float loadKg, bool checksCore = true)
    {
        Check($"{name}: a tampa não abre", moments.Max(m => m.TailgateOpening), o => o == 0, "de abertura");
        Check($"{name}: o peso não muda", moments.Max(m => Math.Abs(m.PayloadKg - loadKg)), kg => kg == 0, "kg");
        if (checksCore) Check($"{name}: nada entregue", (float)run.Shift.DeliveredKg, kg => kg == 0, "kg");
    }

    private void CheckUnloadingHoldsTruck()
    {
        var working = _collections[PullingAway].Moments.Where(m => m.Phase != CollectionPhase.Idle).ToArray();
        Check($"{PullingAway}: descarrega", working.Length, c => c > 0, "quadros");
        if (working.Length == 0) return;
        var drive = Drive(PullingAway);
        var held = drive.Between(working[0].Time + 0.2f, working[^1].Time).Samples;
        Check($"{PullingAway}: não sai do lugar", held.Max(s => Recording.Flat(s.Position - held[0].Position).Length()), m => m < 0.05f, "m");
        Check($"{PullingAway}: depois sai", Recording.Flat(drive.Samples[^1].Position - held[^1].Position).Length(), m => m > 2, "m");
    }
}
