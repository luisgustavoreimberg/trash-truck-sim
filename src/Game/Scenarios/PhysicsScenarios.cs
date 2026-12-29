using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Drops one truck on each spot of the test track, checks how it behaves and exits with 0 or 1.</summary>
public partial class PhysicsScenarios : Node3D
{
    private const double SettleSeconds = 4;
    private const double ObserveSeconds = 5;

    [Export] public PackedScene TruckScene { get; set; } = null!;

    private readonly List<Observation> _observations = [];
    private double _elapsed;

    public override void _Ready()
    {
        foreach (var spot in GetNode("TestTrack/Spots").GetChildren().Cast<Marker3D>())
        {
            var truck = TruckScene.Instantiate<Truck>();
            truck.Transform = spot.GlobalTransform.Translated(Vector3.Up * 0.5f);
            AddChild(truck);
            _observations.Add(new Observation(spot, truck));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _elapsed += delta;
        if (_elapsed < SettleSeconds) return;
        foreach (var observation in _observations) observation.Sample();
        if (_elapsed < SettleSeconds + ObserveSeconds) return;

        var passed = true;
        foreach (var o in _observations)
        {
            passed &= Check($"{o.Name}: todas as rodas apoiadas", o.MinWheelLoad, load => load > 0, "N na roda mais leve");
            passed &= Check($"{o.Name}: sobre a via, não na grama", o.WheelsOnRoad, count => count == o.Truck.Wheels.Count, "rodas");
            passed &= Check($"{o.Name}: não tomba", o.TiltFromSpotDegrees, tilt => tilt < 10, "graus");
            passed &= Check($"{o.Name}: não desliza", o.HorizontalDrift, drift => drift < 0.01f, "m");
            passed &= Check($"{o.Name}: não treme", o.VerticalRange, range => range < 0.002f, "m");
        }

        var flat = _observations.Single(o => o.Name == "Flat");
        var ramp = _observations.Single(o => o.Name == "Ramp");
        var weight = flat.Truck.Mass * 9.8f;
        passed &= Check("Flat: rodas sustentam o peso", flat.TotalLoad / weight, ratio => Math.Abs(ratio - 1) < 0.02f, "do peso");
        passed &= Check("Flat: caminhão nivelado", flat.RearSag, sag => Math.Abs(sag) < 0.005f, "m a mais atrás");
        passed &= Check("Ramp: traseira cede na subida", ramp.RearSag, sag => sag > 0.02f, "m a mais atrás");

        GD.Print(passed ? "APROVADO" : "REPROVADO");
        GetTree().Quit(passed ? 0 : 1);
        SetPhysicsProcess(false);
    }

    private static bool Check(string name, float measured, Func<float, bool> isExpected, string unit)
    {
        var ok = isExpected(measured);
        GD.Print($"[{(ok ? "ok" : "FALHOU")}] {name}: {measured:0.####} {unit}");
        return ok;
    }

    private sealed class Observation(Marker3D spot, Truck truck)
    {
        private readonly List<Vector3> _positions = [];

        public string Name => spot.Name;
        public Truck Truck => truck;
        public float MinWheelLoad { get; private set; } = float.MaxValue;
        public float TotalLoad => truck.Wheels.Sum(w => w.LoadNewtons);
        public float RearSag => AverageCompression(rear: true) - AverageCompression(rear: false);
        public int WheelsOnRoad => truck.Wheels.Count(w => w.GetCollider() is Node ground && ground.Name != "Grass");
        public float TiltFromSpotDegrees =>
            Mathf.RadToDeg(truck.GlobalBasis.Y.AngleTo(spot.GlobalBasis.Y));

        public float HorizontalDrift =>
            _positions.Max(p => new Vector2(p.X - _positions[0].X, p.Z - _positions[0].Z).Length());

        public float VerticalRange => _positions.Max(p => p.Y) - _positions.Min(p => p.Y);

        public void Sample()
        {
            _positions.Add(truck.GlobalPosition);
            MinWheelLoad = Math.Min(MinWheelLoad, truck.Wheels.Min(w => w.LoadNewtons));
        }

        private float AverageCompression(bool rear) =>
            truck.Wheels.Where(w => w.Position.Z > 0 == rear).Average(w => w.Compression);
    }
}
