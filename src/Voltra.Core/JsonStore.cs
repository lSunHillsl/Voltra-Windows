using System.Text;
using System.Text.Json;

namespace Voltra.Core;

// Чтение и безопасная запись файлов настроек в UTF-8 без метки BOM.
public static class JsonStore
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    // Читает JSON с диска; если файла нет или он повреждён, возвращает запасное значение.
    public static T ReadOrDefault<T>(string path, Func<T> fallbackFactory)
    {
        if (!File.Exists(path))
            return fallbackFactory();

        try
        {
            string raw = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw))
                return fallbackFactory();

            T? parsed = JsonSerializer.Deserialize<T>(raw, SerializerOptions);
            return parsed is not null ? parsed : fallbackFactory();
        }
        catch
        {
            return fallbackFactory();
        }
    }

    // Сначала пишет во временный файл рядом и только потом подменяет основной, чтобы не побить его при сбое.
    public static void WriteAtomic<T>(string path, T value)
    {
        string? parent = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(parent))
            Directory.CreateDirectory(parent);

        string tmpPath = $"{path}.{Environment.ProcessId}.tmp";
        string json = JsonSerializer.Serialize(value, SerializerOptions);
        File.WriteAllText(tmpPath, json, Utf8NoBom);
        File.Move(tmpPath, path, overwrite: true);
    }
}