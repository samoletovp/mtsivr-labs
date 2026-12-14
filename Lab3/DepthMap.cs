using System.Buffers.Binary;

namespace DepthMapConverter;

public sealed class DepthMap
{
    public int Height { get; }
    public int Width { get; }
    public double[] Values { get; }

    private DepthMap(int height, int width, double[] values)
    {
        Height = height;
        Width = width;
        Values = values;
    }

    public double this[int row, int column] => Values[row * Width + column];

    public static DepthMap Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 16 || (bytes.Length - 16) % sizeof(double) != 0)
            throw new InvalidDataException("Файл не соответствует формату карты глубин: ожидался заголовок из двух double и массив double.");

        var heightValue = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(0, 8)));
        var widthValue = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(8, 8)));
        if (!double.IsFinite(heightValue) || !double.IsFinite(widthValue) ||
            heightValue < 1 || widthValue < 1 || heightValue != Math.Truncate(heightValue) || widthValue != Math.Truncate(widthValue) ||
            heightValue > int.MaxValue || widthValue > int.MaxValue)
            throw new InvalidDataException("Размеры карты в заголовке некорректны.");

        var height = (int)heightValue;
        var width = (int)widthValue;
        var count = checked(height * width);
        if (bytes.Length != 16L + (long)count * sizeof(double))
            throw new InvalidDataException($"Размер файла не совпадает с заголовком {height} x {width}.");

        var values = new double[count];
        for (var i = 0; i < count; i++)
        {
            var bits = BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(16 + i * sizeof(double), sizeof(double)));
            values[i] = BitConverter.Int64BitsToDouble(bits);
            if (!double.IsFinite(values[i]))
                throw new InvalidDataException($"В карте найдено некорректное значение в позиции {i}.");
        }
        return new DepthMap(height, width, values);
    }
}
