using System.Numerics;

namespace Lab4;

internal sealed record DepthMap(int Height, int Width, double[] Values)
{
    internal static DepthMap Read(string path)
    {
        using var file = File.OpenRead(path);
        using var reader = new BinaryReader(file);
        if (file.Length < 16)
            throw new InvalidDataException("В файле отсутствует заголовок карты.");
        int height = ReadSize(reader);
        int width = ReadSize(reader);
        long count = (long)height * width;
        if (file.Length != 16 + 8 * count || count > 4_000_000)
            throw new InvalidDataException("Длина карты не совпадает с заголовком или карта слишком велика.");

        var values = new double[(int)count];
        for (int i = 0; i < values.Length; i++)
        {
            double value = reader.ReadDouble();
            if (!double.IsFinite(value) || Math.Abs(value) > 1e9)
                throw new InvalidDataException($"Некорректная глубина с индексом {i}.");
            values[i] = value;
        }
        return new DepthMap(height, width, values);
    }

    private static int ReadSize(BinaryReader reader)
    {
        double value = reader.ReadDouble();
        if (value is not (>= 1 and <= 4_000_000) || value != Math.Truncate(value))
            throw new InvalidDataException("Размеры карты должны быть положительными целыми числами.");
        return (int)value;
    }
}

internal readonly record struct Face(int A, int B, int C);

internal sealed record Mesh(Vector3[] Points, Vector3[] Normals, List<Face> Faces)
{
    internal static Mesh Build(DepthMap map)
    {
        int w = map.Width;
        int h = map.Height;
        var indices = new int[map.Values.Length];
        Array.Fill(indices, -1);

        var depths = map.Values.Where(value => value != 0).ToArray();
        if (depths.Length == 0)
            throw new InvalidDataException("В карте нет ненулевых точек.");

        var points = new Vector3[depths.Length];
        var normals = new Vector3[points.Length];
        var faces = new List<Face>();
        double middle = (depths.Min() + depths.Max()) / 2;
        float scale = Math.Max(w, h);
        int next = 0;
        for (int row = 0; row < h; row++)
        for (int col = 0; col < w; col++)
        {
            int i = row * w + col;
            if (map.Values[i] == 0) continue;
            indices[i] = next;
            points[next++] = new Vector3((col - (w - 1) / 2f) / scale,
                                        ((h - 1) / 2f - row) / scale,
                                        (float)((middle - map.Values[i]) / scale));
        }

        for (int row = 0; row < h - 1; row++)
        for (int col = 0; col < w - 1; col++)
        {
            int i = row * w + col;
            int a = indices[i], b = indices[i + w], c = indices[i + w + 1], d = indices[i + 1];
            if (a >= 0 && c >= 0)
            {
                AddFace(a, b, c);
                AddFace(a, c, d);
            }
            else
            {
                AddFace(b, c, d);
                AddFace(a, b, d);
            }
        }

        if (faces.Count == 0)
            throw new InvalidDataException("Соседние точки карты не образуют ни одного треугольника.");
        for (int i = 0; i < normals.Length; i++)
            normals[i] = normals[i] == Vector3.Zero ? Vector3.UnitZ : Vector3.Normalize(normals[i]);
        return new Mesh(points, normals, faces);

        void AddFace(int a, int b, int c)
        {
            if (a < 0 || b < 0 || c < 0) return;
            var cross = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
            faces.Add(new Face(a, b, c));
            normals[a] += cross;
            normals[b] += cross;
            normals[c] += cross;
        }
    }
}
