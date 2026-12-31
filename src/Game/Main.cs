using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>The game: one shift after another in the village. Still has the test track, and shows what each wheel is doing.</summary>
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

    private readonly Earnings _earnings = new();
    private Bin[] _bins = [];
    private Truck? _truck;
    private Shift _shift = null!;
    private Collector _collector = null!;
    private PlayerControls _controls = null!;
    private bool _isCabView;
    private ChaseCamera _chaseCamera = null!;
    private Label _readout = null!;
    private CollectionNotice _notice = null!;
    private Dashboard _dashboard = null!;
    private ShiftMenu _menu = null!;
    private bool _showsReadout = true;

    public Truck Truck => _truck!;
    public Shift Shift => _shift;
    public Collector Collector => _collector;

    public override void _Ready()
    {
        _chaseCamera = GetNode<ChaseCamera>("ChaseCamera");
        _readout = GetNode<Label>("Readout");

        _notice = GetNode<CollectionNotice>("CollectionNotice");
        _dashboard = GetNode<Dashboard>("Dashboard");

        _menu = GetNode<ShiftMenu>("ShiftMenu");

        // The scene has the bins in the order of the route.
        _bins = GetNode("Village/Bins").GetChildren().Cast<Bin>().ToArray();
        PrepareShift();
        _menu.ShowStart(_collector, ProvisionalTerms, Drive);
    }

    /// <summary>A new shift, with another truck at the start, whatever became of the last one.</summary>
    private void PrepareShift()
    {
        // The last shift may have ended with one in the air.
        foreach (var bin in _bins) bin.PutBack();
        var truck = TruckScene.Instantiate<Truck>();
        _shift = new Shift(new Route(_bins.Select(bin => bin.Stop)), truck.Spec.PayloadCapacityKg, ProvisionalTerms);
        _collector = new Collector(_shift, _bins, GetNode<Marker3D>("Village/PowerPlant/UnloadingBay").GlobalTransform);
        DropAt("Village/Spots/Start", truck);
    }

    private void Drive()
    {
        _menu.Hide();
        _controls.Resume();
    }

    private void EndShift()
    {
        _shift.End();
        _earnings.Credit(_shift);
        _menu.ShowSummary(_shift, _earnings, () =>
        {
            PrepareShift();
            Drive();
        });
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_menu.IsOpen || @event is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.C) _collector.TestLoadKg = _collector.TestLoadKg switch { null => _truck!.Spec.PayloadCapacityKg, > 0 => 0, _ => null };
        if (key.Keycode == Key.H) _showsReadout = !_showsReadout;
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

    // Not only keys: the controller buttons have to get here too.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_menu.IsOpen) return;
        if (@event.IsActionPressed("end_shift")) _menu.ShowEnding(_collector, EndShift, Drive);
        if (!@event.IsActionPressed("toggle_camera")) return;
        _isCabView = !_isCabView;
        ShowChosenCamera();
    }

    public override void _PhysicsProcess(double delta)
    {
        var truck = _truck!;
        // Behind the menu the truck brakes in the gear it is in. The game does not pause.
        truck.Commands = _menu.IsOpen
            ? truck.Commands with { Throttle = 0, Brake = 1, Arm = false, Compactor = false }
            : _controls.Next(truck, (float)delta);
        _collector.Step((float)delta);
    }

    public override void _Process(double delta)
    {
        _notice.Show(_collector);
        _notice.Visible = !_menu.IsOpen;
        _readout.Visible = _showsReadout && !_menu.IsOpen;
        var truck = _truck!;
        _dashboard.ShowTruck(truck);
        _dashboard.ShowShift(_collector, truck);
        var wheels = truck.Wheels.Select(w =>
            $"{WheelLabels[w.Name]}: {w.Compression * 100:0.0} cm, {w.LoadNewtons / 1000:0.0} kN, "
            + $"{Dashboard.KmPerHour(w.AngularVelocity * truck.Spec.WheelRadius)} km/h, {GroundLabel(w)}");
        _readout.Text = "Teclado: W/S aceleram e freiam, A/D viram (ou setas), R ré, M manual, Q/E marchas, V câmera, botão direito do mouse olha em volta\n"
            + "Controle: RT acelera, LT freia, analógico esquerdo vira, B ré, X manual, LB/RB marchas, Y câmera, analógico direito olha em volta\n"
            + "Coleta: F ou botão A aciona o braço, G ou direcional para cima aciona o compactador e, de ré na vaga da usina, descarrega   Esc ou Start encerra o turno\n"
            + "C carga de teste: cheio, vazio ou a do turno   H esconde este painel   Soltar o caminhão: 1 plano  2 curva  3 rampa  4 terra  5 descida longa  6 pátio  7 vilarejo  8 descida do vilarejo\n\n"
            + $"Motor: {truck.Powertrain.EngineRpm:0} rpm   Peso: {truck.Mass:0} kg   Entregue: {_shift.DeliveredKg:0} kg\n"
            + $"Condução limpa: {(_shift.HasCollided ? "não, houve colisão" : "sim")}\n\n"
            + "Compressão, força no piso, velocidade da banda e piso por roda\n" + string.Join("\n", wheels);
    }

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
