namespace DepthMapConverter;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
            return 0;
        }

        try
        {
            if (args.Length > 2)
                throw new ArgumentException("Использование: DepthMapConverter <DepthMap_2.dat> [результат.vrml]");
            var input = args[0];
            var output = args.Length == 2 ? args[1] : Path.ChangeExtension(input, ".vrml");
            var map = DepthMap.Load(input);
            VrmlExporter.Export(map, output);
            var valid = map.Values.Count(v => v != 0);
            Console.WriteLine($"Карта загружена: {map.Height} строк x {map.Width} столбцов");
            Console.WriteLine($"Ненулевых точек: {valid} из {map.Values.Length}");
            Console.WriteLine($"VRML 2.0 записан: {Path.GetFullPath(output)}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }
}
