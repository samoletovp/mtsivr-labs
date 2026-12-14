using System.Numerics;

namespace Lab4;

internal static class Renderer
{
    private static readonly Vector3 Background = new(0.022f, 0.029f, 0.040f);

    internal static void Draw(Mesh mesh, Settings settings)
    {
        int width = settings.Image.Width, height = settings.Image.Height;
        var view = Vector3.Normalize(Settings.Vector(settings.Camera.Position) - Settings.Vector(settings.Camera.Target));
        var upAxis = Math.Abs(view.Y) > 0.999f ? Vector3.UnitZ : Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(upAxis, view));
        var up = Vector3.Cross(view, right);
        var target = Settings.Vector(settings.Camera.Target);
        float scale = height / settings.Camera.ViewHeight;
        var pixels = new Vector3[width * height];
        var depths = new float[pixels.Length];
        Array.Fill(pixels, Background);
        Array.Fill(depths, float.NegativeInfinity);

        var projected = new Vector3[mesh.Points.Length];
        for (int i = 0; i < projected.Length; i++)
        {
            var point = mesh.Points[i] - target;
            projected[i] = new Vector3(width / 2f + scale * Vector3.Dot(point, right),
                                       height / 2f - scale * Vector3.Dot(point, up),
                                       Vector3.Dot(point, view));
        }

        var lighting = new Lighting(settings, view);
        foreach (var face in mesh.Faces)
        {
            var a = projected[face.A];
            var b = projected[face.B];
            var c = projected[face.C];
            float area = Edge(a, b, c.X, c.Y);
            if (Math.Abs(area) < 0.000001f) continue;
            int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X))));
            int x1 = Math.Min(width - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
            int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))));
            int y1 = Math.Min(height - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float u = Edge(b, c, x + 0.5f, y + 0.5f) / area;
                float v = Edge(c, a, x + 0.5f, y + 0.5f) / area;
                float w = Edge(a, b, x + 0.5f, y + 0.5f) / area;
                if (u < -1e-5f || v < -1e-5f || w < -1e-5f) continue;
                float z = u * a.Z + v * b.Z + w * c.Z;
                int index = y * width + x;
                if (z <= depths[index]) continue;
                depths[index] = z;
                var normal = u * mesh.Normals[face.A] + v * mesh.Normals[face.B] + w * mesh.Normals[face.C];
                pixels[index] = lighting.Shade(Vector3.Normalize(normal));
            }
        }

        WriteBmp(settings.Image.FileName, width, height, pixels);
    }

    private static float Edge(Vector3 a, Vector3 b, float x, float y) =>
        (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);

    private static void WriteBmp(string path, int width, int height, Vector3[] pixels)
    {
        int stride = (width * 3 + 3) & ~3;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write((ushort)0x4D42);
        writer.Write(54 + stride * height);
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(width);
        writer.Write(height);
        writer.Write((ushort)1);
        writer.Write((ushort)24);
        writer.Write(0);
        writer.Write(stride * height);
        writer.Write(2835);
        writer.Write(2835);
        writer.Write(0);
        writer.Write(0);
        for (int y = height - 1; y >= 0; y--)
        {
            for (int x = 0; x < width; x++)
            {
                var pixel = pixels[y * width + x];
                writer.Write(ToSrgb(pixel.Z));
                writer.Write(ToSrgb(pixel.Y));
                writer.Write(ToSrgb(pixel.X));
            }
            for (int i = width * 3; i < stride; i++) writer.Write((byte)0);
        }
    }

    private static byte ToSrgb(float channel)
    {
        float c = Math.Clamp(channel, 0, 1);
        float srgb = c <= 0.0031308f ? 12.92f * c : 1.055f * MathF.Pow(c, 1 / 2.4f) - 0.055f;
        return (byte)MathF.Round(srgb * 255);
    }
}
