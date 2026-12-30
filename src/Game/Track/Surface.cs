using System.Collections.Generic;
using Godot;

namespace TrashTruck.Game;

/// <summary>
/// What the ground is made of, as felt by the tires. A collider declares it in the "surface" metadata,
/// so any kind of physics node can carry one.
/// </summary>
[GlobalClass]
public partial class Surface : Resource
{
    public static readonly StringName MetadataKey = "surface";
    private static readonly HashSet<ulong> ReportedColliders = [];

    [Export] public string DisplayName { get; set; } = "";

    /// <summary>Peak friction coefficient of a tire at its nominal load.</summary>
    [Export] public float Grip { get; set; }

    /// <summary>Resistance to a freely rolling wheel, as a fraction of its load.</summary>
    [Export] public float RollingResistance { get; set; }

    [Export] public bool IsRoad { get; set; }

    /// <summary>How the ground looks, so that what the player sees is what the tires feel.</summary>
    [Export] public StandardMaterial3D Material { get; set; } = null!;

    /// <summary>Null, plus an error in the log, when the collider does not declare a surface.</summary>
    public static Surface? Of(GodotObject collider)
    {
        if (collider.HasMeta(MetadataKey) && collider.GetMeta(MetadataKey).AsGodotObject() is Surface surface)
            return surface;
        if (ReportedColliders.Add(collider.GetInstanceId()))
            GD.PushError($"Piso sem tipo definido: {(collider as Node)?.GetPath()}. Os pneus não têm aderência nele.");
        return null;
    }
}
