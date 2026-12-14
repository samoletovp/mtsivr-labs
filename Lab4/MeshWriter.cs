using System.Numerics;
using System.Text;

namespace Lab4;

internal static class MeshWriter
{
    internal static void Write(Mesh mesh, Output output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output.FileName)!);
        using var writer = new StreamWriter(output.FileName, false, new UTF8Encoding(false));
        switch (output.Format)
        {
            case "obj":
                WriteObj(mesh, writer);
                break;
            case "stl":
                WriteStl(mesh, writer);
                break;
            case "ply":
                WritePly(mesh, writer);
                break;
        }
    }

    private static void WriteObj(Mesh mesh, TextWriter writer)
    {
        writer.WriteLine("# Depth map surface");
        foreach (var point in mesh.Points) writer.WriteLine("v " + Coordinates(point));
        foreach (var normal in mesh.Normals) writer.WriteLine("vn " + Coordinates(normal));
        foreach (var (a, b, c) in mesh.Faces)
            writer.WriteLine(FormattableString.Invariant(
                $"f {a + 1}//{a + 1} {b + 1}//{b + 1} {c + 1}//{c + 1}"));
    }

    private static void WriteStl(Mesh mesh, TextWriter writer)
    {
        writer.WriteLine("solid depth_map");
        foreach (var (a, b, c) in mesh.Faces)
        {
            var p = mesh.Points[a];
            var q = mesh.Points[b];
            var r = mesh.Points[c];
            var normal = Vector3.Normalize(Vector3.Cross(q - p, r - p));
            writer.WriteLine("  facet normal " + Coordinates(normal));
            writer.WriteLine("    outer loop");
            writer.WriteLine("      vertex " + Coordinates(p));
            writer.WriteLine("      vertex " + Coordinates(q));
            writer.WriteLine("      vertex " + Coordinates(r));
            writer.WriteLine("    endloop");
            writer.WriteLine("  endfacet");
        }
        writer.WriteLine("endsolid depth_map");
    }

    private static void WritePly(Mesh mesh, TextWriter writer)
    {
        writer.WriteLine("ply");
        writer.WriteLine("format ascii 1.0");
        writer.WriteLine($"element vertex {mesh.Points.Length}");
        foreach (var field in new[] { "x", "y", "z", "nx", "ny", "nz" })
            writer.WriteLine("property float " + field);
        writer.WriteLine($"element face {mesh.Faces.Count}");
        writer.WriteLine("property list uchar int vertex_indices");
        writer.WriteLine("end_header");
        for (int i = 0; i < mesh.Points.Length; i++)
            writer.WriteLine(Coordinates(mesh.Points[i]) + " " + Coordinates(mesh.Normals[i]));
        foreach (var (a, b, c) in mesh.Faces)
            writer.WriteLine(FormattableString.Invariant($"3 {a} {b} {c}"));
    }

    private static string Coordinates(Vector3 p) => FormattableString.Invariant($"{p.X:R} {p.Y:R} {p.Z:R}");
}
