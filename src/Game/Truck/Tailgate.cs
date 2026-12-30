using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>The rear of the truck, which swings up to let the load out, and the waste that falls from it.</summary>
public partial class Tailgate : Node3D
{
    private const float OpenAngleDegrees = 75;
    /// <summary>Where the rear is hinged to the closed part of the truck.</summary>
    private static readonly Vector3 Hinge = new(0, 2.5f, 1.74f);
    /// <summary>How many times each bag falls in a whole unloading, and how far apart the bags start.</summary>
    private const float Falls = 5;
    /// <summary>Past the ground, which hides the bags from there on.</summary>
    private const float FallEndsAt = -0.8f;

    private Node3D _door = null!;
    private Node3D[] _bags = [];
    private Vector3[] _starts = [];

    /// <summary>From closed (0) to fully open (1).</summary>
    public float Opening { get; private set; }

    public override void _Ready()
    {
        _door = GetNode<Node3D>("Door");
        _bags = [.. GetNode("Waste").GetChildren().Cast<Node3D>()];
        _starts = [.. _bags.Select(bag => bag.Position)];
        Drop(1);
    }

    public void Open(float opening)
    {
        Opening = opening;
        var turn = new Basis(Vector3.Left, Mathf.DegToRad(OpenAngleDegrees) * Mathf.SmoothStep(0, 1, opening));
        _door.Transform = new(turn, Hinge - turn * Hinge);
    }

    /// <summary>Lets the load out, from the first of it (0) to nothing left (1).</summary>
    public void Drop(float progress)
    {
        for (var i = 0; i < _bags.Length; i++)
        {
            var falls = progress * Falls - (float)i / _bags.Length;
            var fall = Mathf.PosMod(falls, 1);
            _bags[i].Visible = falls >= 0 && falls < Falls - 1;
            // Pushed out at an even pace, clear of the bumper, and ever faster down.
            _bags[i].Position = new(_starts[i].X, Mathf.Lerp(_starts[i].Y, FallEndsAt, fall * fall), Mathf.Lerp(_starts[i].Z, 3.3f, Mathf.Min(1, fall * 1.6f)));
        }
    }
}
