using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>The hopper with the waste just tipped into it, and the blade that presses it into the closed part of the truck.</summary>
public partial class Compactor : Node3D
{
    private const float BladeRest = -0.42f;
    private const float BladeEnd = 0.45f;
    private const float BagRadius = 0.29f;
    /// <summary>Share of the emptying each bag takes to fall. The next ones leave the bin a little later.</summary>
    private const float FallTime = 0.4f;
    /// <summary>Inside the tipped bin.</summary>
    private static readonly Vector3 BagStart = new(0.72f, 1.95f, 0);

    private Node3D _blade = null!;
    private Node3D[] _bags = [];
    private Vector3[] _landed = [];

    /// <summary>How far the blade is from its resting place, in m.</summary>
    public float BladeTravel => _blade.Position.Z - BladeRest;

    public override void _Ready()
    {
        _blade = GetNode<Node3D>("Blade");
        _bags = [.. GetNode("Waste").GetChildren().Cast<Node3D>()];
        _landed = [.. _bags.Select(bag => bag.Position)];
        Compact(1);
    }

    /// <summary>Drops the waste into the hopper, from none of it (0) to all of it (1).</summary>
    public void Fill(float progress)
    {
        for (var i = 0; i < _bags.Length; i++)
        {
            var fall = Mathf.Clamp((progress - i * (1 - FallTime) / (_bags.Length - 1)) / FallTime, 0, 1);
            _bags[i].Visible = fall > 0;
            // Even sideways and ever faster down.
            _bags[i].Position = BagStart.Lerp(_landed[i], fall) with { Y = Mathf.Lerp(BagStart.Y, _landed[i].Y, fall * fall) };
        }
    }

    /// <summary>Moves the blade across the hopper with the waste ahead of it, and back empty.</summary>
    public void Compact(float progress)
    {
        const float PressedAt = 0.55f;
        const float ReturnsAt = 0.65f;
        var stroke = progress < ReturnsAt ? Mathf.SmoothStep(0, PressedAt, progress) : 1 - Mathf.SmoothStep(ReturnsAt, 1, progress);
        _blade.Position = Vector3.Back * Mathf.Lerp(BladeRest, BladeEnd, stroke);
        for (var i = 0; i < _bags.Length; i++)
        {
            _bags[i].Visible = progress < PressedAt;
            _bags[i].Position = _landed[i] with { Z = Mathf.Max(_landed[i].Z, _blade.Position.Z + BagRadius) };
        }
    }
}
