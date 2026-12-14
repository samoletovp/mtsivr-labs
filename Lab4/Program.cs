using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Lab4;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            if (args.Length != 1)
                throw new ArgumentException("Запуск: dotnet run --project Lab4 -- <config.json>");

            var settings = Settings.Load(args[0]);
            var map = DepthMap.Read(settings.Input.FileName);
            Mesh mesh = Mesh.Build(map);
            Renderer.Draw(mesh, settings);
            MeshWriter.Write(mesh, settings.Output);
            Console.WriteLine($"Карта: {map.Height} × {map.Width}; вершин: {mesh.Points.Length}; граней: {mesh.Faces.Count}.");
            Console.WriteLine($"BMP: {settings.Image.FileName}");
            Console.WriteLine($"{settings.Output.Format.ToUpperInvariant()}: {settings.Output.FileName}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or JsonException
                                   or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }
}
