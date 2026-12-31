using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>
/// The bin of a collection stop, with its front (-Z) turned to the road. It is not solid: standing at the edge of the road,
/// it would be in the way of the wheels, and would push the truck when lifted.
/// </summary>
public partial class Bin : MeshInstance3D
{
    private Node3D _lid = null!;
    private CollectionStop? _stop;

    [Export] public float WasteKg { get; set; }

    /// <summary>How the player knows the stop.</summary>
    [Export] public string DisplayName { get; set; } = "";

    /// <summary>Always the same one, as the shift tells stops apart by identity.</summary>
    public CollectionStop Stop => _stop ??= new CollectionStop(WasteKg, WasteType.Residential);

    /// <summary>Where it stands, in the world, and goes back to after being emptied.</summary>
    public Transform3D Place { get; private set; }

    public override void _Ready()
    {
        _lid = GetNode<Node3D>("Lid");
        Place = GlobalTransform;
    }

    public void MoveTo(Transform3D pose)
    {
        GlobalTransform = pose;
        // Hinged at the back, the lid only falls open with the bin past lying down.
        var tilt = pose.Basis.Y.AngleTo(Vector3.Up);
        _lid.Rotation = Vector3.Right * Mathf.Max(0, tilt - Mathf.Pi / 2);
    }

    public void PutBack() => MoveTo(Place);
}
