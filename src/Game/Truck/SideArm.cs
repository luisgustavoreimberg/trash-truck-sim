using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Arm on the right side of the truck that tips a bin into the hopper. It only takes poses: who runs the collection decides when.
/// Its origin is the ground below the middle of the hopper, with X to the right of the truck.
/// </summary>
public partial class SideArm : Node3D
{
    /// <summary>Shares of the way up in which the arm gets to the bin and closes on it.</summary>
    private const float ReachedAt = 0.24f;
    private const float GrippedAt = 0.3f;

    private const float OpenJaw = 0.48f;
    private const float ClosedJaw = 0.312f;

    private const float MastX = 1.105f;
    private const float MastBottom = 0.52f;
    private const float MastTop = 1.76f;

    private static readonly Vector3 GripOnBin = new(0, 0.55f, -0.285f);
    /// <summary>A gripped bin seen from the gripper, whose X points at the bin. The front of the bin (-Z) faces the truck.</summary>
    private static readonly Transform3D BinInGripper = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), Vector3.Zero) * new Transform3D(Basis.Identity, -GripOnBin);

    // Where the gripper goes. Folded, it points up, within the width of the mirrors.
    private static readonly Transform3D Folded = new(new Basis(Vector3.Back, Mathf.Pi / 2), new(1.18f, 0.9f, 0));
    private static readonly Transform3D BesideTruck = new(Basis.Identity, new(1.24f, 0.8f, 0));
    private static readonly Transform3D AboveRim = new(Basis.Identity, new(1.24f, 1.95f, 0));
    private static readonly Transform3D Tipped = new(new Basis(Vector3.Back, Mathf.DegToRad(135)), new(1, 2.2f, 0));

    private Node3D _mast = null!;
    private Node3D _boom = null!;
    private Node3D _gripper = null!;
    private Node3D _frontJaw = null!;
    private Node3D _rearJaw = null!;

    /// <summary>Holds the truck in place for as long as it is true.</summary>
    public bool IsMoving { get; set; }

    public override void _Ready()
    {
        _mast = GetNode<Node3D>("Mast");
        _boom = GetNode<Node3D>("Boom");
        _gripper = GetNode<Node3D>("Gripper");
        _frontJaw = GetNode<Node3D>("Gripper/FrontJaw");
        _rearJaw = GetNode<Node3D>("Gripper/RearJaw");
        Pose(Folded, ClosedJaw);
    }

    /// <summary>Takes the pose of a moment between folded (0) and with the bin tipped over the hopper (1).</summary>
    /// <param name="binPlace">Where the bin stands in the world.</param>
    /// <returns>Where the bin is at that moment. It stays in its place until gripped.</returns>
    public Transform3D Lift(Transform3D binPlace, float progress)
    {
        // Worked out at every step, as the truck sinks on its springs with the weight.
        var atBin = GlobalTransform.AffineInverse() * binPlace * BinInGripper.AffineInverse();
        if (progress < GrippedAt)
        {
            var reach = progress / ReachedAt;
            // First along the rail, then down around the bin, and only then up against it.
            var besideBin = new Transform3D(Basis.Identity, new(Folded.Origin.X, atBin.Origin.Y, atBin.Origin.Z));
            var foldedByBin = Folded with { Origin = Folded.Origin with { Z = atBin.Origin.Z } };
            var pose = Between(reach, 0, 0.35f, Folded, foldedByBin);
            if (reach > 0.35f) pose = Between(reach, 0.35f, 0.7f, foldedByBin, besideBin);
            if (reach > 0.7f) pose = Between(reach, 0.7f, 1, besideBin, atBin);
            var jaw = reach < 1
                ? Mathf.Lerp(ClosedJaw, OpenJaw, Mathf.SmoothStep(0, 0.35f, reach))
                : Mathf.Lerp(OpenJaw, ClosedJaw, Mathf.SmoothStep(ReachedAt, GrippedAt, progress));
            Pose(pose, jaw);
            return binPlace;
        }

        var lift = (progress - GrippedAt) / (1 - GrippedAt);
        var gripper = lift < 0.3f ? Between(lift, 0, 0.3f, atBin, BesideTruck)
            : lift < 0.65f ? Between(lift, 0.3f, 0.65f, BesideTruck, AboveRim)
            : Between(lift, 0.65f, 1, AboveRim, Tipped);
        Pose(gripper, ClosedJaw);
        return GlobalTransform * gripper * BinInGripper;
    }

    private static Transform3D Between(float moment, float start, float end, Transform3D from, Transform3D to) =>
        from.InterpolateWith(to, Mathf.SmoothStep(start, end, moment));

    private void Pose(Transform3D gripper, float jaw)
    {
        _gripper.Transform = gripper;
        _frontJaw.Position = Vector3.Forward * jaw;
        _rearJaw.Position = Vector3.Back * jaw;

        _mast.Position = Vector3.Back * gripper.Origin.Z;
        var from = new Vector3(MastX, Mathf.Clamp(gripper.Origin.Y, MastBottom, MastTop), gripper.Origin.Z);
        var reach = gripper.Origin - from;
        _boom.Transform = new Transform3D(
            new Basis(Vector3.Back, Mathf.Atan2(reach.Y, reach.X)) * Basis.FromScale(new(reach.Length(), 1, 1)), from);
    }
}
