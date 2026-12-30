using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Builds flat-shaded meshes out of simple solids with chamfered edges, one surface per material.</summary>
public sealed class LowPolyMesh
{
    private readonly Dictionary<Material, SurfaceTool> _surfaces = [];

    /// <summary>Box with every edge chamfered.</summary>
    public LowPolyMesh Box(Material material, Vector3 center, Vector3 size, float chamfer = 0.02f, Basis? turn = null)
    {
        var half = size / 2;
        var c = Mathf.Min(chamfer, Mathf.Min(half.X, Mathf.Min(half.Y, half.Z)) * 0.9f);
        // The corner points of a chamfered box are those of three boxes, each full size along a single axis.
        var points = new List<Vector3>();
        foreach (var x in new[] { -1, 1 })
            foreach (var y in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                    points.AddRange([
                        new(x * half.X, y * (half.Y - c), z * (half.Z - c)),
                        new(x * (half.X - c), y * half.Y, z * (half.Z - c)),
                        new(x * (half.X - c), y * (half.Y - c), z * half.Z)]);

        foreach (var x in new[] { -1, 0, 1 })
            foreach (var y in new[] { -1, 0, 1 })
                foreach (var z in new[] { -1, 0, 1 })
                    if (x != 0 || y != 0 || z != 0) Side(material, points, new Vector3(x, y, z), center, turn ?? Basis.Identity);
        return this;
    }

    /// <summary>Outline drawn from the side, as (z, y), stretched along X from one side of the center to the other.</summary>
    public LowPolyMesh Extrude(Material material, Vector2[] outline, float width, float chamfer = 0.03f, float centerX = 0)
    {
        if (SignedArea(outline) < 0) outline = [.. outline.Reverse()];
        var inset = Inset(outline, chamfer);
        var half = width / 2;
        Vector3 At(Vector2 p, float x) => new(centerX + x, p.Y, p.X);

        var triangles = Geometry2D.TriangulatePolygon(inset);
        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 0; i < triangles.Length; i += 3)
                Face(material, Vector3.Right * side, At(inset[triangles[i]], side * half), At(inset[triangles[i + 1]], side * half), At(inset[triangles[i + 2]], side * half));
            for (var i = 0; i < outline.Length; i++)
            {
                var next = (i + 1) % outline.Length;
                Face(material, Outward(outline[i], outline[next]) + Vector3.Right * side,
                    At(outline[i], side * (half - chamfer)), At(outline[next], side * (half - chamfer)), At(inset[next], side * half), At(inset[i], side * half));
            }
        }

        for (var i = 0; i < outline.Length; i++)
        {
            var next = (i + 1) % outline.Length;
            Face(material, Outward(outline[i], outline[next]),
                At(outline[i], chamfer - half), At(outline[next], chamfer - half), At(outline[next], half - chamfer), At(outline[i], half - chamfer));
        }

        return this;
    }

    /// <summary>Turns an outline of (radius, height) points around an axis. A radius of 0 closes the end.</summary>
    public LowPolyMesh Lathe(Material material, Vector3 origin, Vector2[] outline, int sides, Basis? turn = null)
    {
        var basis = turn ?? Basis.Identity;
        Vector3 At(Vector2 p, float step) => new(p.X * Mathf.Cos(Mathf.Tau * step / sides), p.Y, p.X * Mathf.Sin(Mathf.Tau * step / sides));
        for (var i = 0; i + 1 < outline.Length; i++)
        {
            var along = outline[i + 1] - outline[i];
            for (var s = 0; s < sides; s++)
            {
                var outward = At(new(along.Y, -along.X), s + 0.5f);
                var corners = new[] { At(outline[i], s), At(outline[i], s + 1), At(outline[i + 1], s + 1), At(outline[i + 1], s) }.Distinct();
                Face(material, basis * outward, [.. corners.Select(p => origin + basis * p)]);
            }
        }

        return this;
    }

    public LowPolyMesh Cylinder(Material material, Vector3 center, float radius, float length, int sides = 12, float chamfer = 0.01f, Basis? turn = null) =>
        Lathe(material, center, [new(0, -length / 2), new(radius - chamfer, -length / 2), new(radius, -length / 2 + chamfer),
            new(radius, length / 2 - chamfer), new(radius - chamfer, length / 2), new(0, length / 2)], sides, turn);

    /// <summary>Straight bar between two points.</summary>
    public LowPolyMesh Bar(Material material, Vector3 from, Vector3 to, float radius, int sides = 6)
    {
        var up = (to - from).Normalized();
        return Cylinder(material, (from + to) / 2, radius, from.DistanceTo(to), sides, radius * 0.2f, new Basis(new Quaternion(Vector3.Up, up)));
    }

    /// <summary>Flat face with 3 or 4 corners in order, seen from the side the direction points to.</summary>
    public LowPolyMesh Face(Material material, Vector3 outward, params Vector3[] corners)
    {
        if (!_surfaces.TryGetValue(material, out var surface))
        {
            _surfaces[material] = surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            surface.SetMaterial(material);
        }

        for (var i = 1; i + 1 < corners.Length; i++)
        {
            Vector3 a = corners[0], b = corners[i], c = corners[i + 1];
            var normal = (b - a).Cross(c - a);
            if (normal.LengthSquared() < 1e-12f) continue;
            // Godot draws the side from which the corners run clockwise.
            if (normal.Dot(outward) > 0) (b, c) = (c, b);
            else normal = -normal;
            foreach (var corner in new[] { a, b, c })
            {
                surface.SetNormal(normal.Normalized());
                surface.AddVertex(corner);
            }
        }

        return this;
    }

    public ArrayMesh Build()
    {
        var mesh = new ArrayMesh();
        foreach (var surface in _surfaces.Values) surface.Commit(mesh);
        return mesh;
    }

    /// <summary>The face of a convex solid made of the points farthest in a direction.</summary>
    private void Side(Material material, List<Vector3> points, Vector3 octant, Vector3 center, Basis turn)
    {
        bool Belongs(Vector3 p, int skip) => Enumerable.Range(0, 3).All(axis => octant[axis] == 0 || Mathf.Sign(p[axis]) == octant[axis])
            && octant[skip] != 0 && Mathf.IsEqualApprox(Mathf.Abs(p[skip]), points.Max(q => q[skip]));
        var face = points.Where(p => Enumerable.Range(0, 3).Any(axis => Belongs(p, axis))).ToArray();
        var middle = face.Aggregate(Vector3.Zero, (sum, p) => sum + p) / face.Length;
        var right = (face[0] - middle).Normalized();
        var up = octant.Normalized().Cross(right);
        var ordered = face.OrderBy(p => Mathf.Atan2((p - middle).Dot(up), (p - middle).Dot(right)));
        Face(material, turn * octant, [.. ordered.Select(p => center + turn * p)]);
    }

    private static Vector3 Outward(Vector2 from, Vector2 to) => new(0, -(to - from).X, (to - from).Y);

    private static float SignedArea(Vector2[] outline) =>
        outline.Select((p, i) => p.Cross(outline[(i + 1) % outline.Length])).Sum() / 2;

    private static Vector2[] Inset(Vector2[] outline, float distance) => [.. outline.Select((p, i) =>
    {
        var before = (p - outline[(i + outline.Length - 1) % outline.Length]).Normalized();
        var after = (outline[(i + 1) % outline.Length] - p).Normalized();
        Vector2 n1 = new(-before.Y, before.X), n2 = new(-after.Y, after.X);
        return p + (n1 + n2) * distance / Mathf.Max(1 + n1.Dot(n2), 0.3f);
    })];
}
