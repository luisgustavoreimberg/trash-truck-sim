using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Physics prototype: lets the player drive and collect in the village and on the test track, and shows what each wheel is doing.</summary>
public partial class Main : Node3D
{
    [Export] public PackedScene TruckScene { get; set; } = null!;
    [Export] public DrivingSettings Settings { get; set; } = null!;

    private static readonly Dictionary<string, string> WheelLabels = new()
    {
        ["FrontLeft"] = "Dianteira esquerda",
        ["FrontRight"] = "Dianteira direita",
        ["RearLeft"] = "Traseira esquerda",
        ["RearRight"] = "Traseira direita",
    };

    /// <summary>To be tuned with the whole shift playable.</summary>
    private static readonly ServiceTerms ProvisionalTerms = new(Value: 1000, Xp: 100, CleanDrivingXp: 50);

    private Truck? _truck;
    private Shift _shift = null!;
    private Collector _collector = null!;
    private PlayerControls _controls = null!;
    private bool _isCabView;
    private ChaseCamera _chaseCamera = null!;
    private Label _readout = null!;
    private CollectionNotice _notice = null!;

    public override void _Ready()
    {
        _chaseCamera = GetNode<ChaseCamera>("ChaseCamera");
        _readout = GetNode<Label>("Readout");

        _notice = GetNode<CollectionNotice>("CollectionNotice");

        // The scene has the bins in the order of the route.
        var bins = GetNode("Village/Bins").GetChildren().Cast<Bin>().ToArray();
        var truck = TruckScene.Instantiate<Truck>();
        _shift = new Shift(new Route(bins.Select(bin => bin.Stop)), truck.Spec.PayloadCapacityKg, ProvisionalTerms);
        _collector = new Collector(_shift, bins, GetNode<Marker3D>("Village/PowerPlant/UnloadingBay").GlobalTransform);
        DropAt("Village/Spots/Start", truck);
        GD.Print($"Turno iniciado. Paradas pendentes: {_shift.PendingStops.Count}");
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.C) _collector.TestLoadKg = _collector.TestLoadKg switch { null => _truck!.Spec.PayloadCapacityKg, > 0 => 0, _ => null };
        if (key.Keycode == Key.H) _readout.Visible = !_readout.Visible;
        var spot = key.Keycode switch
        {
            Key.Key1 => "TestTrack/Spots/Flat",
            Key.Key2 => "TestTrack/Spots/Curve",
            Key.Key3 => "TestTrack/Spots/Ramp",
            Key.Key4 => "TestTrack/Spots/Dirt",
            Key.Key5 => "TestTrack/Spots/Descent",
            Key.Key6 => "TestTrack/Spots/Yard",
            Key.Key7 => "Village/Spots/Start",
            Key.Key8 => "Village/Spots/Descent",
            _ => null,
        };
        if (spot is not null) DropAt(spot, TruckScene.Instantiate<Truck>());
    }

    // Not only keys: the controller button has to get here too.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("toggle_camera")) return;
        _isCabView = !_isCabView;
        ShowChosenCamera();
    }

    public override void _PhysicsProcess(double delta)
    {
        var truck = _truck!;
        truck.Commands = _controls.Next(truck, (float)delta);
        _collector.Step((float)delta);
    }

    public override void _Process(double delta)
    {
        _notice.Show(_collector);
        var truck = _truck!;
        var wheels = truck.Wheels.Select(w =>
            $"{WheelLabels[w.Name]}: {w.Compression * 100:0.0} cm, {w.LoadNewtons / 1000:0.0} kN, "
            + $"{KmPerHour(w.AngularVelocity * truck.Spec.WheelRadius)} km/h, {GroundLabel(w)}");
        var hottest = truck.Wheels.Select(w => w.Brake).MaxBy(b => b.TemperatureC)!;
        _readout.Text = "Teclado: W/S aceleram e freiam, A/D viram (ou setas), R ré, M manual, Q/E marchas, V câmera, botão direito do mouse olha em volta\n"
            + "Controle: RT acelera, LT freia, analógico esquerdo vira, B ré, X manual, LB/RB marchas, Y câmera, analógico direito olha em volta\n"
            + "Coleta: F ou botão A aciona o braço, G ou direcional para cima aciona o compactador e, de ré na vaga da usina, descarrega\n"
            + "C carga de teste: cheio, vazio ou a do turno   H esconde este painel   Soltar o caminhão: 1 plano  2 curva  3 rampa  4 terra  5 descida longa  6 pátio  7 vilarejo  8 descida do vilarejo\n\n"
            + $"Velocidade: {KmPerHour(truck.ForwardSpeed)} km/h   Marcha: {GearLabel(truck.Powertrain.Gear)}   "
            + $"Câmbio: {(truck.Commands.ManualGear is null ? "automático" : "manual")}   Motor: {truck.Powertrain.EngineRpm:0} rpm   "
            + $"Peso: {truck.Mass:0} kg   Carga do turno: {_shift.PayloadKg:0} kg   Entregue: {_shift.DeliveredKg:0} kg\n"
            + $"Condução limpa: {(_shift.HasCollided ? "não, houve colisão" : "sim")}\n"
            + $"Freio mais quente: {hottest.TemperatureC:0} °C, com {hottest.Strength(truck.Spec) * 100:0}% da força\n\n"
            + "Compressão, força no piso, velocidade da banda e piso por roda\n" + string.Join("\n", wheels);
    }

    // Whole number, so a parked truck does not read as "-0".
    private static int KmPerHour(float metersPerSecond) => Mathf.RoundToInt(metersPerSecond * 3.6f);

    private static string GearLabel(int gear) => gear switch { < 0 => "ré", 0 => "neutro", _ => $"{gear}ª" };

    private static string GroundLabel(Wheel wheel) =>
        !wheel.IsColliding() ? "no ar" : wheel.Surface?.DisplayName ?? "piso sem tipo";

    private void DropAt(string spotPath, Truck truck)
    {
        _truck?.QueueFree();
        var spot = GetNode<Marker3D>(spotPath);
        _truck = truck;
        _truck.Transform = spot.GlobalTransform.Translated(Vector3.Up);
        _truck.PayloadKg = _collector.PayloadKg;
        AddChild(_truck);
        _collector.Use(_truck);
        GetNode<EngineSound>("EngineSound").Truck = _truck;
        _controls = new(Settings);
        _chaseCamera.Follow(_truck);
        ShowChosenCamera();
    }

    // The cab camera does not draw the visual layer of the windows, which are opaque.
    private void ShowChosenCamera()
    {
        _chaseCamera.IsInUse = !_isCabView;
        (_isCabView ? _truck!.GetNode<Camera3D>("CabCamera") : _chaseCamera.Camera).MakeCurrent();
    }
}
