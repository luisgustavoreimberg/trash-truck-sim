using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>What the driver keeps an eye on: the truck, its load and brakes, and the stop to head for.</summary>
public partial class Dashboard : PanelContainer
{
    private Label _speed = null!;
    private Label _gear = null!;
    private Label _load = null!;
    private ProgressBar _loadBar = null!;
    private Label _brakes = null!;
    private Label _alert = null!;
    private Label _stop = null!;
    private Label _where = null!;
    private Label _pending = null!;

    private static readonly Color HotColor = new(1, 0.8f, 0.2f);
    private static readonly Color FadingColor = new(1, 0.4f, 0.3f);

    /// <summary>Every line on show, from top to bottom.</summary>
    public string Text => string.Join("\n", new[] { _speed, _gear, _load, _brakes, _alert, _stop, _where, _pending }.Select(label => label.Text));

    /// <summary>How full the load bar is, from 0 to 1.</summary>
    public double LoadFraction => _loadBar.Value;

    public override void _Ready()
    {
        Label Line(string name) => GetNode<Label>($"Lines/{name}");
        (_speed, _gear, _load, _brakes) = (Line("Speed"), Line("Gear"), Line("Load"), Line("Brakes"));
        (_alert, _stop, _where, _pending) = (Line("Alert"), Line("Stop"), Line("Where"), Line("Pending"));
        _loadBar = GetNode<ProgressBar>("Lines/LoadBar");
    }

    public void ShowTruck(Truck truck)
    {
        // Without sign, as the gear already says which way it goes.
        _speed.Text = $"{KmPerHour(Mathf.Abs(truck.ForwardSpeed))} km/h";
        var gear = truck.Powertrain.Gear switch { < 0 => "ré", 0 => "neutro", var forward => $"{forward}ª" };
        _gear.Text = $"Marcha: {gear} ({(truck.Commands.ManualGear is null ? "automático" : "manual")})";

        var hottest = truck.Wheels.Select(w => w.Brake).MaxBy(b => b.TemperatureC)!;
        _brakes.Text = $"Freios: {hottest.TemperatureC:0} °C";
        var isFading = hottest.Strength(truck.Spec) < 1;
        _alert.Text = isFading ? "(!) FREIOS PERDENDO FORÇA" : hottest.TemperatureC >= truck.Spec.BrakeWarningC ? "(!) FREIOS QUENTES" : "";
        _alert.Modulate = isFading ? FadingColor : HotColor;
    }

    public void ShowShift(Collector collector, Truck truck)
    {
        var capacity = truck.Spec.PayloadCapacityKg;
        _load.Text = $"Carga: {collector.PayloadKg:0} / {capacity:0} kg";
        _loadBar.Value = collector.PayloadKg / capacity;

        if (collector.NextBin is { } next)
        {
            _stop.Text = $"Próxima: {next.DisplayName}";
            _where.Text = $"{Mathf.RoundToInt(truck.GlobalPosition.DistanceTo(next.Place.Origin))} m, {Direction(truck, next.Place.Origin)}";
        }
        else
        {
            _stop.Text = "Todas as paradas concluídas";
            _where.Text = collector.HasLoadToDeliver ? "Descarregue na usina" : "";
        }

        _pending.Text = $"Paradas pendentes: {collector.PendingCount} de {collector.StopCount}";
    }

    /// <summary>Whole number, so a parked truck does not read as "-0".</summary>
    public static int KmPerHour(float metersPerSecond) => Mathf.RoundToInt(metersPerSecond * 3.6f);

    /// <summary>Roughly where a point is, as the driver sees it.</summary>
    private static string Direction(Truck truck, Vector3 point)
    {
        var local = truck.ToLocal(point);
        return Mathf.RadToDeg(Mathf.Atan2(local.X, -local.Z)) switch
        {
            >= -45 and <= 45 => "à frente",
            > 45 and < 135 => "à direita",
            < -45 and > -135 => "à esquerda",
            _ => "atrás",
        };
    }
}
