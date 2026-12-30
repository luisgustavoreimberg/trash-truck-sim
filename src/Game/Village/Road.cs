using System.Collections.Generic;
using Godot;

namespace TrashTruck.Game;

public enum RoadEnd
{
    /// <summary>No continuation yet. Only a roadwork barrier may close it.</summary>
    Unfinished,
    /// <summary>Leads to another road or to a place, as the power plant.</summary>
    Connected,
}

/// <summary>A road along the curve of this path, which is its center line at ground level. It makes its own pavement, solid and with a surface.</summary>
public partial class Road : Path3D
{
    private const float Thickness = 0.6f;
    /// <summary>Length of each piece of pavement, short enough for curves to look round.</summary>
    private const float PieceLength = 1;

    [Export] public float Width { get; set; }
    [Export] public Surface Surface { get; set; } = null!;
    [Export] public Material Paving { get; set; } = null!;
    [Export] public RoadEnd Start { get; set; }
    [Export] public RoadEnd Finish { get; set; }

    public float Length => Curve.GetBakedLength();

    public override void _Ready()
    {
        var half = Width / 2;
        var pavement = new CsgPolygon3D
        {
            Polygon = [new(-half, -Thickness), new(-half, 0), new(half, 0), new(half, -Thickness)],
            Mode = CsgPolygon3D.ModeEnum.Path,
            PathLocal = true,
            PathIntervalType = CsgPolygon3D.PathIntervalTypeEnum.Distance,
            PathInterval = PieceLength,
            PathRotation = CsgPolygon3D.PathRotationEnum.Path,
            Material = Paving,
            UseCollision = true,
        };
        pavement.SetMeta(Surface.MetadataKey, Surface);
        AddChild(pavement);
        pavement.PathNode = pavement.GetPathTo(this);
    }

    /// <summary>Points and headings below are in the space of the village, as is the curve.</summary>
    public Vector3 CenterAt(float offset) => Curve.SampleBaked(offset, cubic: true);

    /// <summary>Level direction of the road, from start to finish.</summary>
    public Vector3 HeadingAt(float offset)
    {
        var ahead = CenterAt(Mathf.Min(offset + 0.2f, Length)) - CenterAt(Mathf.Max(offset - 0.2f, 0));
        return new Vector3(ahead.X, 0, ahead.Z).Normalized();
    }

    public Vector3 ClosestCenter(Vector3 point) => Curve.GetClosestPoint(point);

    /// <summary>Level distance from the edge of the road, negative on it. The road does not go past its ends.</summary>
    public float DistanceFromEdge(Vector3 point)
    {
        var offset = Curve.GetClosestOffset(point);
        var away = point - CenterAt(offset);
        away.Y = 0;
        var fromSide = away.Length() - Width / 2;
        if (offset <= 0) return Mathf.Max(fromSide, -away.Dot(HeadingAt(0)));
        return offset >= Length ? Mathf.Max(fromSide, away.Dot(HeadingAt(Length))) : fromSide;
    }

    /// <summary>Where the road starts and finishes, each with the direction that leaves the road.</summary>
    public IEnumerable<(RoadEnd Kind, Vector3 Position, Vector3 Outward)> Ends =>
    [
        (Start, CenterAt(0), -HeadingAt(0)),
        (Finish, CenterAt(Length), HeadingAt(Length)),
    ];
}
