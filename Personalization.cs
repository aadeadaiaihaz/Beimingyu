using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Beimingyu;

internal sealed record Personalization
{
    private static readonly string SettingsPath = Path.Combine(AppContext.BaseDirectory, "UserSettings.json");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public string Accent { get; init; } = "#007C8F";
    public string Theme { get; init; } = "light";
    public string Language { get; init; } = "zh-CN";
    public bool NoticeExpanded { get; init; } = true;
    public string Font { get; init; } = "Segoe UI, Microsoft YaHei UI";
    public string Wallpaper { get; init; } = "";
    public int WallpaperOpacity { get; init; } = 25;
    public bool WallpaperFit { get; init; }
    public string StartupMode { get; init; } = "off";
    public string StartupImage { get; init; } = "";
    public string StartupVideo { get; init; } = "";
    public int StartupSeconds { get; init; } = 3;
    public bool StartupMuted { get; init; } = true;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; init; }

    public static (Personalization Settings, string Message) Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<Personalization>(File.ReadAllText(SettingsPath), JsonOptions)
                ?? throw new JsonException();
            return (settings, "");
        }
        catch (FileNotFoundException) { return (new(), ""); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return (new(), Localization.T("无法读取 UserSettings.json，当前使用默认外观。"));
        }
    }

    public void Save()
    {
        string temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temporary, SettingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public static bool TryAccent(string? text, out Color color)
    {
        color = Paint.ColorOf("#007C8F");
        if (text?.Length != 7 || text[0] != '#' ||
            !uint.TryParse(text.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier, null, out uint rgb))
            return false;
        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    public static string ResolveFile(string path) => Path.GetFullPath(path, AppContext.BaseDirectory);

    public static BitmapImage ReadImage(string path)
    {
        using var input = File.OpenRead(ResolveFile(path));
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = input;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static bool CanReport(Exception e) => e is IOException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException or InvalidOperationException or System.Runtime.InteropServices.COMException;
}
