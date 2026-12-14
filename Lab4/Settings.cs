using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lab4;

internal sealed record Input(string FileName);
internal sealed record Output(string FileName, string Format);
internal sealed record Image(string FileName, int Width, int Height);
internal sealed record Camera(float[] Position, float[] Target, float ViewHeight);
internal sealed record Light(float[] Direction, float Intensity);
internal sealed record Material(float[] Color, float Ambient, float Diffuse, float Specular,
                                float Shininess, float Roughness, float F0);

internal sealed record Settings(Input Input, Output Output, Image Image, Camera Camera,
                                Light Light, string ReflectionModel, Material Material)
{
    internal static Settings Load(string path)
    {
        var configPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(configPath)!;
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(configPath), options);
        Require(s is { Input: not null, Output: not null, Image: not null,
                       Camera: not null, Light: not null, Material: not null },
                "Ожидаются блоки input, output, image, camera, light и material.");
        s = s! with
        {
            Input = s.Input with { FileName = Resolve(directory, s.Input.FileName) },
            Output = s.Output with { FileName = Resolve(directory, s.Output.FileName) },
            Image = s.Image with { FileName = Resolve(directory, s.Image.FileName) }
        };
        Require(new[] { configPath, s.Input.FileName, s.Output.FileName, s.Image.FileName }
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4,
                "Пути к конфигурации, карте и двум выходным файлам должны различаться.");
        Require(s.ReflectionModel is "lambert" or "blinn-phong" or "cook-torrance",
                "reflection_model: lambert, blinn-phong или cook-torrance.");
        Require(s.Output.Format is "obj" or "stl" or "ply", "output.format: obj, stl или ply.");
        Require(Path.GetExtension(s.Output.FileName).Equals("." + s.Output.Format, StringComparison.OrdinalIgnoreCase),
                "Расширение выходной модели должно совпадать с output.format.");
        Require(Path.GetExtension(s.Image.FileName).Equals(".bmp", StringComparison.OrdinalIgnoreCase),
                "Расширение файла изображения должно быть .bmp.");
        Require(s.Image.Width is >= 1 and <= 4096 && s.Image.Height is >= 1 and <= 4096,
                "Размеры изображения должны находиться в пределах 1…4096.");
        var direction = Vector(s.Light.Direction);
        var sight = Vector(s.Camera.Target) - Vector(s.Camera.Position);
        Require(direction.LengthSquared() > 0.000001f && sight.LengthSquared() > 0.000001f,
                "Направление света и направление камеры должны быть ненулевыми.");
        Require(s.Camera.ViewHeight is >= 0.001f and <= 1000 && s.Light.Intensity is >= 0 and <= 10,
                "Недопустимый масштаб камеры или интенсивность света.");
        var m = s.Material;
        Vector(m.Color);
        Require(m.Color.All(Unit) && Unit(m.Ambient) && Unit(m.Diffuse) &&
                Unit(m.Specular) && Unit(m.F0) && m.Shininess is >= 1 and <= 1024 &&
                m.Roughness is >= 0.03f and <= 1,
                "Недопустимые параметры материала. См. допустимые диапазоны в README.");
        return s;
    }

    private static bool Unit(float value) => value is >= 0 and <= 1;

    private static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool ok, string error)
    {
        if (!ok) throw new InvalidDataException(error);
    }

    private static string Resolve(string directory, string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? throw new InvalidDataException("Пустое имя файла в конфигурации.")
            : Path.GetFullPath(name, directory);

    internal static Vector3 Vector(float[]? a)
    {
        Require(a is { Length: 3 } && a.All(x => float.IsFinite(x) && MathF.Abs(x) <= 10000),
                "Вектор должен содержать три конечных числа по модулю не более 10000.");
        return new Vector3(a[0], a[1], a[2]);
    }
}
