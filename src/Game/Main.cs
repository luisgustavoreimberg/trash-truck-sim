using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Physics prototype: lets the player drive on the test track and shows what each wheel is doing.</summary>
public partial class Main : Node3D
{
    [Export] public PackedScene TruckScene { get; set; } = null!;

    private static readonly Dictionary<string, string> WheelLabels = new()
    {
        ["FrontLeft"] = "Dianteira esquerda",
        ["FrontRight"] = "Dianteira direita",
        ["RearLeft"] = "Traseira esquerda",
        ["RearRight"] = "Traseira direita",
    };

    /// <summary>Provisional until T08: how fast the keys turn the steering, in full turns to one side per second.</summary>
    private const float SteeringRate = 2;

    /// <summary>
    /// Provisional until T08: time for the key to press the brake all the way, in s. All at once would lock the
    /// wheels at every touch, and locked wheels neither steer nor heat the brakes.
    /// </summary>
    private const float BrakePressTime = 1;

    private Truck? _truck;
    private bool _reverse;
    private bool _isFull;
    private int? _manualGear;
    private Camera3D _camera = null!;
    private Label _readout = null!;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera");
        _readout = GetNode<Label>("Readout");

        var shift = new Shift(new Route([new CollectionStop(wasteKg: 40)]));
        GD.Print($"Turno iniciado. Paradas pendentes: {shift.PendingStops.Count}");

        DropTruckAt("Flat");
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        SwitchControls(key.Keycode);
        var spot = key.Keycode switch
        {
            Key.Key1 => "Flat",
            Key.Key2 => "Curve",
            Key.Key3 => "Ramp",
            Key.Key4 => "Dirt",
            Key.Key5 => "Descent",
            _ => null,
        };
        if (spot is not null) DropTruckAt(spot);
    }

    private void SwitchControls(Key key)
    {
        var engaged = Mathf.Max(1, _truck!.Powertrain.Gear);
        var highest = _truck.Spec.GearRatios.Length;
        switch (key)
        {
            case Key.C: _isFull = !_isFull; break;
            case Key.R: _reverse = !_reverse; break;
            case Key.M: _manualGear = _manualGear is null ? engaged : null; break;
            case Key.E when _manualGear < highest: _manualGear++; break;
            case Key.Q when _manualGear > 1: _manualGear--; break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var truck = _truck!;
        truck.PayloadKg = ChosenPayload(truck);
        var steering = Pressed(Key.D, Key.Right) - Pressed(Key.A, Key.Left);
        truck.Commands = new(
            Throttle: Pressed(Key.W, Key.Up),
            Brake: Pressed(Key.S, Key.Down) * Mathf.Min(1, truck.Commands.Brake + (float)delta / BrakePressTime),
            Steering: Mathf.MoveToward(truck.Commands.Steering, steering, SteeringRate * (float)delta),
            Reverse: _reverse,
            ManualGear: _manualGear);

        PlaceCamera(1 - Mathf.Exp(-5 * (float)delta));
    }

    public override void _Process(double delta)
    {
        var truck = _truck!;
        var wheels = truck.Wheels.Select(w =>
            $"{WheelLabels[w.Name]}: {w.Compression * 100:0.0} cm, {w.LoadNewtons / 1000:0.0} kN, "
            + $"{KmPerHour(w.AngularVelocity * truck.Spec.WheelRadius)} km/h, {GroundLabel(w)}");
        var hottest = truck.Wheels.Select(w => w.Brake).MaxBy(b => b.TemperatureC)!;
        _readout.Text = "Dirigir: W/S ou setas aceleram e freiam, A/D ou setas viram\n"
            + "Câmbio: R liga e desliga a ré, M alterna automático e manual, Q/E reduzem e sobem a marcha\n"
            + "Carga: C alterna entre vazio e cheio\n"
            + "Soltar o caminhão: 1 plano   2 curva   3 rampa   4 terra   5 descida longa\n\n"
            + $"Velocidade: {KmPerHour(truck.ForwardSpeed)} km/h   Marcha: {GearLabel(truck.Powertrain.Gear)}   "
            + $"Câmbio: {(_manualGear is null ? "automático" : "manual")}   Motor: {truck.Powertrain.EngineRpm:0} rpm   "
            + $"Peso: {truck.Mass:0} kg\n"
            + $"Freio mais quente: {hottest.TemperatureC:0} °C, com {hottest.Strength(truck.Spec) * 100:0}% da força\n\n"
            + "Compressão, força no piso, velocidade da banda e piso por roda\n" + string.Join("\n", wheels);
    }

    // Whole number, so a parked truck does not read as "-0".
    private static int KmPerHour(float metersPerSecond) => Mathf.RoundToInt(metersPerSecond * 3.6f);

    private float ChosenPayload(Truck truck) => _isFull ? truck.Spec.PayloadCapacityKg : 0;

    private static string GearLabel(int gear) => gear switch { < 0 => "ré", 0 => "neutro", _ => $"{gear}ª" };

    private static string GroundLabel(Wheel wheel) =>
        !wheel.IsColliding() ? "no ar" : wheel.Surface?.DisplayName ?? "piso sem tipo";

    private static float Pressed(Key letter, Key arrow) =>
        Input.IsKeyPressed(letter) || Input.IsKeyPressed(arrow) ? 1 : 0;

    private void DropTruckAt(string spotName)
    {
        _truck?.QueueFree();
        var spot = GetNode<Marker3D>($"TestTrack/Spots/{spotName}");
        _truck = TruckScene.Instantiate<Truck>();
        _truck.Transform = spot.GlobalTransform.Translated(Vector3.Up);
        _truck.PayloadKg = ChosenPayload(_truck);
        AddChild(_truck);
        GetNode<EngineSound>("EngineSound").Truck = _truck;
        _reverse = false;
        _manualGear = null;
        PlaceCamera(1);
    }

    /// <summary>Behind the truck, following its heading but not its roll and pitch.</summary>
    /// <param name="weight">1 jumps straight into place, less glides towards it.</param>
    private void PlaceCamera(float weight)
    {
        var backwards = _truck!.GlobalBasis.Z.Slide(Vector3.Up).Normalized();
        var target = _truck.GlobalPosition + backwards * 9 + Vector3.Up * 4;
        _camera.Position = _camera.Position.Lerp(target, weight);
        _camera.LookAt(_truck.GlobalPosition + Vector3.Up);
    }
}
