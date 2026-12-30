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

    [ExportGroup("Looking around")]
    /// <summary>In degrees per pixel dragged.</summary>
    [Export] public float MouseLookSensitivity { get; set; }

    /// <summary>In degrees per second with the stick all the way.</summary>
    [Export] public float StickLookRate { get; set; }

    /// <summary>Limits up and down, relative to the view from behind.</summary>
    [Export] public float LookLowestDegrees { get; set; }

    [Export] public float LookHighestDegrees { get; set; }

    /// <summary>After this long without looking around, in s, the camera goes back behind a moving truck.</summary>
    [Export] public float LookReturnDelay { get; set; }

    /// <summary>In m/s. Slower than this, the camera stays where the player left it.</summary>
    [Export] public float LookReturnSpeed { get; set; }
}
