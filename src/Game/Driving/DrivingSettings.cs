using Godot;

namespace TrashTruck.Game;

/// <summary>How the keyboard presses the controls and where the chase camera sits. Values live in the .tres file.</summary>
[GlobalClass]
public partial class DrivingSettings : Resource
{
    [ExportGroup("Keyboard")]
    /// <summary>Turn of the steering command per second, towards a side and back to center.</summary>
    [Export] public float SteeringRate { get; set; }

    [Export] public float ThrottlePressRate { get; set; }
    [Export] public float ThrottleReleaseRate { get; set; }

    /// <summary>All at once would lock the wheels at every touch, and locked wheels neither steer nor heat the brakes.</summary>
    [Export] public float BrakePressRate { get; set; }

    [Export] public float BrakeReleaseRate { get; set; }

    [ExportGroup("Chase camera")]
    [Export] public float CameraDistance { get; set; }

    /// <summary>Above the truck origin, as are the two below.</summary>
    [Export] public float CameraHeight { get; set; }

    [Export] public float CameraTargetHeight { get; set; }

    /// <summary>Where the arm starts. Above the roof, so that a wall behind does not push the camera into the truck.</summary>
    [Export] public float CameraArmHeight { get; set; }

    /// <summary>How fast the camera swings behind the truck when it turns.</summary>
    [Export] public float CameraTurnRate { get; set; }
}
