using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImageRotator.Core;

/// <summary>Тема оформления приложения.</summary>
public enum AppTheme
{
    Light,
    Dark,
}

/// <summary>
/// Пользовательские настройки приложения. Сохраняются в JSON в профиле пользователя
/// (%AppData%\ImageRotator\settings.json) и восстанавливаются при следующем запуске.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Тема оформления (светлая/тёмная).</summary>
    public AppTheme Theme { get; set; } = AppTheme.Dark;

    /// <summary>Цвет фона холста в формате #RRGGBB.</summary>
    public string CanvasColor { get; set; } = "#3C3C3F";

    /// <summary>Показывать ли сетку по умолчанию.</summary>
    public bool ShowGrid { get; set; }

    /// <summary>Путь к файлу настроек.</summary>
    [JsonIgnore]
    public static string FilePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ImageRotator", "settings.json");

    /// <summary>Загружает настройки с диска; при отсутствии/ошибке возвращает значения по умолчанию.</summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // Битый файл настроек не должен мешать запуску — откатываемся к умолчаниям.
        }
        return new AppSettings();
    }

    /// <summary>Сохраняет настройки на диск (создаёт папку при необходимости).</summary>
    public void Save()
    {
        try
        {
            string dir = System.IO.Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(dir);
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // Сохранение настроек не критично — молча игнорируем ошибки ввода-вывода.
        }
    }
}
