using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

// The driving dashboard: what it shows, against what the truck and the shift really are at that moment.
public partial class PhysicsScenarios
{
    private const string BehindBin = "Parada atrás do caminhão";
    private const string Reversing = "Ré";
    private const string GearboxSwitch = "Troca de câmbio";
    private const string LongDescent = "Descida longa em 4ª";
    private const string VillageDescent = "Descida do vilarejo em 4ª";
    private const string HotAlert = "(!) FREIOS QUENTES";
    private const string FadingAlert = "(!) FREIOS PERDENDO FORÇA";

    private static readonly string[] OrdinaryDrives = ["Vilarejo vazio", "Vilarejo cheio", "Anda e para cheio"];
    private static readonly string[] WatchedDrives = [Reversing, GearboxSwitch, LongDescent, VillageDescent, .. OrdinaryDrives];

    /// <summary>One for all: each moment is read right after it is shown.</summary>
    private Dashboard _dashboard = null!;

    private readonly record struct DashboardMoment(
        float Time, float ForwardSpeed, int Gear, bool IsManual, float HottestC, float Strength, DashboardLines Lines)
    {
        public string Speed => Lines.Speed;
        public string Gearbox => Lines.Gearbox;
        public string Brakes => Lines.Brakes;
        public string Alert => Lines.Alert;
    }

    private sealed record DashboardLines(
        string Speed, string Gearbox, string Load, string Brakes, string Alert, string Stop, string Where, string Pending)
    {
        public static DashboardLines Of(string text) => text.Split('\n') is [var speed, var gearbox, var load, var brakes, var alert, var stop, var where, var pending]
            ? new(speed, gearbox, load, brakes, alert, stop, where, pending)
            : throw new ArgumentException($"Unexpected dashboard text: {text}", nameof(text));
    }

    /// <summary>The whole game, in a world of its own, to see that it feeds its dashboard.</summary>
    private SubViewport? _game;
    private DashboardLines? _gameLines;
    private float _gameTime;

    private readonly Dictionary<string, List<DashboardMoment>> _watched = WatchedDrives.ToDictionary(name => name, _ => new List<DashboardMoment>());

    private void AddDashboard()
    {
        _dashboard = GD.Load<PackedScene>("res://Driving/Dashboard.tscn").Instantiate<Dashboard>();
        AddChild(_dashboard);

        _game = new SubViewport { OwnWorld3D = true };
        _game.AddChild(GD.Load<PackedScene>("res://Main.tscn").Instantiate());
        AddChild(_game);
    }

    private void WatchDashboard()
    {
        _gameTime += 1f / Engine.PhysicsTicksPerSecond;
        if (_game is not null && _gameTime > 1)
        {
            _gameLines = DashboardLines.Of(_game.GetNode<Dashboard>("Main/Dashboard").Text);
            _game.QueueFree();
            _game = null;
        }

        foreach (var (name, moments) in _watched)
        {
            var drive = Drive(name);
            if (drive.HasEnded) continue;
            var truck = drive.Truck;
            _dashboard.ShowTruck(truck);
            var brake = truck.Wheels.Select(w => w.Brake).MaxBy(b => b.TemperatureC)!;
            moments.Add(new(drive.Time, truck.ForwardSpeed, truck.Powertrain.Gear, truck.Commands.ManualGear is not null,
                brake.TemperatureC, brake.Strength(truck.Spec), DashboardLines.Of(_dashboard.Text)));
        }
    }

    private void CheckDashboard()
    {
        CheckDashboardDriving();
        CheckDashboardBrakes();
        CheckDashboardLoad();
        CheckDashboardStops();
        CheckGameDashboard();
    }

    private void CheckGameDashboard()
    {
        var shown = _gameLines!;
        var stops = VillageBins.Length;
        Check($"Painel no jogo ({shown.Speed} | {shown.Load} | {shown.Stop} | {shown.Pending})",
            (shown.Speed, shown.Load, shown.Stop, shown.Pending) == ("0 km/h", $"Carga: 0 / {CollectingTruck.PayloadCapacityKg:0} kg",
                $"Próxima: {VillageBins[0].DisplayName}", $"Paradas pendentes: {stops} de {stops}") ? 1 : 0, ok => ok == 1, "sim");
    }

    private void CheckDashboardDriving()
    {
        static string Speed(float metersPerSecond) => $"{Math.Abs(Mathf.RoundToInt(metersPerSecond * 3.6f))} km/h";
        static string Gearbox(DashboardMoment m) =>
            $"Marcha: {(m.Gear < 0 ? "ré" : m.Gear == 0 ? "neutro" : $"{m.Gear}ª")} ({(m.IsManual ? "manual" : "automático")})";

        foreach (var name in new[] { Reversing, GearboxSwitch })
        {
            Check($"Painel em \"{name}\": velocidade diferente da do caminhão", _watched[name].Count(m => m.Speed != Speed(m.ForwardSpeed)), c => c == 0, "quadros");
            Check($"Painel em \"{name}\": marcha ou câmbio diferentes dos do caminhão", _watched[name].Count(m => m.Gearbox != Gearbox(m)), c => c == 0, "quadros");
        }

        var reversing = _watched[Reversing];
        Check("Painel andando: mostra velocidade e marcha para frente", reversing.Count(m => m.ForwardSpeed > 2 && m.Gearbox.Contains('ª') && m.Speed != "0 km/h"), c => c > 0, "quadros");
        Check("Painel de ré: mostra a ré e a velocidade", reversing.Count(m => m.ForwardSpeed < -1 && m.Gearbox.Contains(": ré") && m.Speed is not ("" or "0 km/h")), c => c > 0, "quadros");
        var manual = _watched[GearboxSwitch];
        Check("Painel no manual: mostra 2ª e manual", manual.Count(m => m.Time is > 9 and < 12 && m.Gearbox != "Marcha: 2ª (manual)"), c => c == 0, "quadros diferentes");
        Check("Painel de volta ao automático", manual[^1].Gearbox.Contains("(automático)") ? 1 : 0, ok => ok == 1, "sim");
    }

    private void CheckDashboardBrakes()
    {
        foreach (var (name, notice) in new[] { (LongDescent, 3f), (VillageDescent, 1.5f) })
        {
            var moments = _watched[name];
            var hot = moments.FirstOrDefault(m => m.Alert == HotAlert);
            var faded = moments.FirstOrDefault(m => m.Strength < 1);
            Check($"Painel em \"{name}\": alerta de freio quente com toda a força", hot.Lines is null ? 0 : hot.Strength, s => s == 1, "da força");
            Check($"Painel em \"{name}\": antecedência do alerta à perda de força", hot.Lines is null || faded.Lines is null ? 0 : faded.Time - hot.Time, s => s > notice, "s");
            Check($"Painel em \"{name}\": quadros perdendo força sem o alerta de perda", moments.Count(m => m.Strength < 1 && m.Alert != FadingAlert), c => c == 0, "quadros");
            Check($"Painel em \"{name}\": alerta de perda com toda a força", moments.Count(m => m.Strength == 1 && m.Alert == FadingAlert), c => c == 0, "quadros");
            Check($"Painel em \"{name}\": mudanças do alerta", moments.Zip(moments.Skip(1)).Count(p => p.First.Alert != p.Second.Alert), c => c is >= 2 and <= 4, "vezes");
            Check($"Painel em \"{name}\": temperatura diferente da do freio mais quente",
                moments.Count(m => m.Brakes != $"Freios: {m.HottestC:0} °C"), c => c == 0, "quadros");
        }

        foreach (var name in OrdinaryDrives)
        {
            Check($"Painel em \"{name}\": freio mais quente", _watched[name].Max(m => m.HottestC), c => c > 40, "°C");
            Check($"Painel em \"{name}\": quadros com alerta de freio", _watched[name].Count(m => m.Alert != ""), c => c == 0, "quadros");
        }
    }

    private static string LoadLine(CollectionMoment moment) => DashboardLines.Of(moment.Dashboard).Load;

    /// <summary>Next stop, where it is and how many are pending.</summary>
    private static (string Stop, string Where, string Pending) StopLines(CollectionMoment moment)
    {
        var lines = DashboardLines.Of(moment.Dashboard);
        return (lines.Stop, lines.Where, lines.Pending);
    }

    private void CheckDashboardLoad()
    {
        var run = _collections[WholeTrip];
        var work = run.Moments.Where(m => m.Phase == CollectionPhase.Unloading).ToArray();
        Check("Painel: carga diferente da pedida ao caminhão", run.Moments.Count(m => LoadLine(m) != $"Carga: {m.PayloadKg:0} / {CollectingTruck.PayloadCapacityKg:0} kg"), c => c == 0, "quadros");
        foreach (var (when, moment, kg) in new[]
        {
            ("antes da coleta", run.At(ArmAt), 0), ("depois da coleta", run.At(CompactedAt), 2000),
            ("depois da descarga", run.At(work.Length == 0 ? 0 : work[^1].Time + 0.1f), 0), ("depois da retomada", run.Moments[^1], 600),
        }) Check($"Painel: carga {when} ({LoadLine(moment)})", LoadLine(moment) == $"Carga: {kg} / 2500 kg" ? 1 : 0, ok => ok == 1, "sim");
        Check("Painel: barra da carga", (float)run.At(CompactedAt).LoadFraction, f => Math.Abs(f - 0.8f) < 0.001f, "da capacidade");
    }

    private void CheckDashboardStops()
    {
        var names = VillageBins.Select(b => b.DisplayName).ToArray();
        Check("Paradas do vilarejo: nomes distintos", names.Where(n => n != "").Distinct().Count(), c => c == names.Length, "nomes");

        void Shows(string what, CollectionMoment moment, string stop, string where, string pending)
        {
            var shown = StopLines(moment);
            Check($"Painel {what} ({shown.Stop} | {shown.Where} | {shown.Pending})", shown == (stop, where, pending) ? 1 : 0, ok => ok == 1, "sim");
        }

        // Distances from the middle of the truck, 0.86 m behind the arm the bins are placed from.
        foreach (var (name, where) in new[]
        {
            ("Lixeira 2 m à frente", "4 m, à frente"), ("Lixeira longe do lado", "4 m, à direita"),
            ("Lixeira à esquerda", "2 m, à esquerda"), (BehindBin, "11 m, atrás"),
        })
        {
            var run = _collections[name];
            Shows($"em \"{name}\"", run.At(ArmAt), $"Próxima: {run.Bins[0].DisplayName}", where, "Paradas pendentes: 1 de 1");
        }

        var drive = Drive(DrivenUp);
        var drivenUp = _collections[DrivenUp];
        var bin = drivenUp.Bins[0];
        Check("Painel: distância diferente da real ao chegar na parada",
            drive.Samples.Zip(drivenUp.Moments).Count(p => StopLines(p.Second).Pending == "Paradas pendentes: 1 de 1"
                && !StopLines(p.Second).Where.StartsWith($"{Mathf.RoundToInt(p.First.Position.DistanceTo(bin.Place.Origin))} m,")), c => c == 0, "quadros");
        Check("Painel: distâncias diferentes mostradas ao chegar", drivenUp.Moments.Select(m => StopLines(m).Where).Distinct().Count(), c => c > 10, "textos");

        var trip = _collections[WholeTrip];
        Shows("antes da primeira coleta", trip.At(ArmAt), $"Próxima: {trip.Bins[0].DisplayName}", "2 m, à direita", "Paradas pendentes: 2 de 2");
        var next = trip.At(CompactedAt);
        Check($"Painel passa à próxima parada ({StopLines(next).Stop} | {StopLines(next).Pending})",
            StopLines(next).Stop == $"Próxima: {trip.Bins[1].DisplayName}" && StopLines(next).Pending == "Paradas pendentes: 1 de 2" ? 1 : 0, ok => ok == 1, "sim");
        Check("Painel: a distância muda com a próxima parada", StopLines(next).Where != StopLines(trip.At(ArmAt)).Where ? 1 : 0, ok => ok == 1, "sim");
        Shows("com tudo coletado e carga a bordo", trip.Moments[^1], "Todas as paradas concluídas", "Descarregue na usina", "Paradas pendentes: 0 de 2");
        Shows("com tudo coletado e sem carga", _collections[RespawnInBay(hasFallen: true)].Moments[^1], "Todas as paradas concluídas", "", "Paradas pendentes: 0 de 1");
    }
}
