using System.Globalization;
using System.Text;

namespace DepthMapConverter;

public static class VrmlExporter
{
    public static void Export(DepthMap map, string path)
    {
        var valid = map.Values.Where(v => v != 0).ToArray();
        if (valid.Length == 0) throw new InvalidDataException("Карта не содержит ненулевых значений глубины.");

        var center = valid.Average();
        var scale = Math.Max(map.Width, map.Height);
        var sb = new StringBuilder(checked(map.Width * map.Height * 34));
        var pointIndices = new int[map.Values.Length];
        Array.Fill(pointIndices, -1);
        var nextPointIndex = 0;
        sb.AppendLine("#VRML V2.0 utf8");
        sb.AppendLine("Shape {");
        sb.AppendLine("  appearance Appearance {");
        sb.AppendLine("    material Material { diffuseColor 0.28 0.58 0.82 specularColor 0.25 0.25 0.25 shininess 0.25 }");
        sb.AppendLine("  }");
        sb.AppendLine("  geometry IndexedFaceSet {");
        sb.AppendLine("    solid FALSE");
        sb.AppendLine("    creaseAngle 0.8");
        sb.AppendLine("    coord Coordinate {");
        sb.AppendLine("      point [");
        for (var row = 0; row < map.Height; row++)
        for (var col = 0; col < map.Width; col++)
        {
            var z = map[row, col];
            if (z == 0) continue;
            pointIndices[row * map.Width + col] = nextPointIndex++;
            var x = (col - (map.Width - 1) / 2.0) / scale;
            var y = (center - z) / scale;
            var depth = ((map.Height - 1) / 2.0 - row) / scale;
            sb.Append("        ").Append(F(x)).Append(' ').Append(F(y)).Append(' ').Append(F(depth)).AppendLine(",");
        }
        sb.AppendLine("      ]");
        sb.AppendLine("    }");
        sb.AppendLine("    coordIndex [");
        for (var row = 0; row < map.Height - 1; row++)
        for (var col = 0; col < map.Width - 1; col++)
        {
            var a = row * map.Width + col;
            var b = (row + 1) * map.Width + col;
            var c = (row + 1) * map.Width + col + 1;
            var d = row * map.Width + col + 1;
            // Skip faces touching zero-depth samples: these mark the background.
            if (map.Values[a] == 0 || map.Values[b] == 0 || map.Values[c] == 0 || map.Values[d] == 0) continue;
            sb.Append("      ").Append(pointIndices[a]).Append(' ').Append(pointIndices[b]).Append(' ').Append(pointIndices[c]).Append(' ').Append(pointIndices[d]).AppendLine(" -1,");
        }
        sb.AppendLine("    ]");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }
    private static string F(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
