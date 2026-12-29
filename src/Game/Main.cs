using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Physics prototype: drops the truck on a spot of the test track and shows its suspension.</summary>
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

    private Truck? _truck;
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
        var spot = key.Keycode switch
        {
            Key.Key1 => "Flat",
            Key.Key2 => "Curve",
            Key.Key3 => "Ramp",
            Key.Key4 => "Dirt",
            _ => null,
        };
        if (spot is not null) DropTruckAt(spot);
    }

    public override void _Process(double delta)
    {
        var wheels = _truck!.Wheels.Select(w =>
            $"{WheelLabels[w.Name]}: {w.Compression * 100:0.0} cm, {w.LoadNewtons / 1000:0.0} kN");
        _readout.Text = "Soltar o caminhão: 1 plano   2 curva   3 rampa   4 terra\n\n"
            + "Compressão e carga por roda\n" + string.Join("\n", wheels);
    }

    private void DropTruckAt(string spotName)
    {
        _truck?.QueueFree();
        var spot = GetNode<Marker3D>($"TestTrack/Spots/{spotName}");
        _truck = TruckScene.Instantiate<Truck>();
        _truck.Transform = spot.GlobalTransform.Translated(Vector3.Up);
        AddChild(_truck);

        _camera.Position = spot.GlobalPosition + spot.GlobalBasis.X * 9 - spot.GlobalBasis.Z * 4 + Vector3.Up * 3;
        _camera.LookAt(spot.GlobalPosition + Vector3.Up);
    }
}
