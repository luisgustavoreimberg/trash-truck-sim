using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Shapes the ground around the roads of the village and the walls that keep the player on them.</summary>
public sealed class VillageBuilder(IReadOnlyList<Road> roads)
{
    private const float Cell = 2;
    private const float Margin = 40;
    /// <summary>Ground level with the road past its edge. Wider than the diagonal of a cell, so no slope cuts through the pavement.</summary>
    private const float Shoulder = 3;
    private const float DropFromRoad = 0.08f;

    private const float WallPiece = 1;
    /// <summary>From the edge of the road to the wall.</summary>
    public const float WallGap = 0.4f;
    private const float WallThickness = 0.35f;
    private const float WallHeight = 1.1f;
    private const float WallFooting = 0.6f;

    public LowPolyMesh Terrain(Material grass)
    {
        var points = roads.SelectMany(r => r.Curve.GetBakedPoints()).ToArray();
        var from = new Vector2(points.Min(p => p.X) - Margin, points.Min(p => p.Z) - Margin);
        var columns = Mathf.CeilToInt((points.Max(p => p.X) + Margin - from.X) / Cell);
        var rows = Mathf.CeilToInt((points.Max(p => p.Z) + Margin - from.Y) / Cell);

        var ground = new Vector3[columns + 1, rows + 1];
        for (var x = 0; x <= columns; x++)
            for (var z = 0; z <= rows; z++)
                ground[x, z] = OnGround(new(from.X + x * Cell, 0, from.Y + z * Cell));

        var mesh = new LowPolyMesh();
        for (var x = 0; x < columns; x++)
            for (var z = 0; z < rows; z++)
                mesh.Face(grass, Vector3.Up, ground[x, z], ground[x + 1, z], ground[x + 1, z + 1], ground[x, z + 1]);
        return mesh;
    }

    /// <summary>Walls along both sides of every road, open where another road goes through.</summary>
    public LowPolyMesh Walls(Material stone)
    {
        var mesh = new LowPolyMesh();
        foreach (var road in roads)
            foreach (var side in new[] { -1, 1 })
            {
                var pieces = Mathf.CeilToInt(road.Length / WallPiece);
                var sections = Enumerable.Range(0, pieces + 1).Select(i => WallSection(road, side, road.Length * i / pieces)).ToArray();
                foreach (var (a, b) in sections.Zip(sections.Skip(1)))
                {
                    // Half a piece away from the other road, so that none sticks out over it.
                    var middle = (a[0] + b[0]) / 2;
                    if (roads.Any(other => other != road && other.DistanceFromEdge(middle) < WallPiece / 2)) continue;
                    AddPiece(mesh, stone, a, b);
                }
            }
        return mesh;
    }

    /// <summary>Height of the closest roads, each weighing less the farther it is.</summary>
    private Vector3 OnGround(Vector3 point)
    {
        float heights = 0, weights = 0;
        foreach (var road in roads)
        {
            // Closest seen from above: a road must not attract a point only for being at its height.
            var center = ClosestFromAbove(road, point);
            var distance = new Vector2(center.X - point.X, center.Z - point.Z).Length() - road.Width / 2 - Shoulder;
            var weight = 1 / Mathf.Pow(Mathf.Max(distance, 0) + 0.3f, 3);
            heights += center.Y * weight;
            weights += weight;
        }

        return point with { Y = heights / weights - DropFromRoad };
    }

    private static Vector3 ClosestFromAbove(Road road, Vector3 point)
    {
        // Repeated at the height just found, the closest point settles on the one closest from above.
        for (var i = 0; i < 6; i++) point.Y = road.ClosestCenter(point).Y;
        return road.ClosestCenter(point);
    }

    /// <summary>Inner bottom, inner top, outer top and outer bottom corners.</summary>
    private static Vector3[] WallSection(Road road, int side, float offset)
    {
        var outward = road.HeadingAt(offset).Cross(Vector3.Up) * side;
        var inner = road.CenterAt(offset) + outward * (road.Width / 2 + WallGap);
        var outer = inner + outward * WallThickness;
        return [inner + Vector3.Down * WallFooting, inner + Vector3.Up * WallHeight, outer + Vector3.Up * WallHeight, outer + Vector3.Down * WallFooting];
    }

    private static void AddPiece(LowPolyMesh mesh, Material stone, Vector3[] a, Vector3[] b)
    {
        var outward = a[3] - a[0];
        var along = b[0] - a[0];
        mesh.Face(stone, -outward, a[0], a[1], b[1], b[0]);
        mesh.Face(stone, Vector3.Up, a[1], a[2], b[2], b[1]);
        mesh.Face(stone, outward, a[2], a[3], b[3], b[2]);
        mesh.Face(stone, -along, a);
        mesh.Face(stone, along, b);
    }
}
