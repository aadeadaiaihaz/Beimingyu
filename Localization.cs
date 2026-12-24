using System.Globalization;
using System.Text.Json;
using System.Windows;

namespace Beimingyu;

internal static class Localization
{
    private static readonly Dictionary<string, string[]> Translations = ReadTranslations();
    private static int column = -1;

    private static Dictionary<string, string[]> ReadTranslations()
    {
        using var stream = typeof(Localization).Assembly.GetManifestResourceStream("Beimingyu.Translations.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string[]>>(stream)!;
    }

    public static void SetLanguage(string language)
    {
        column = language switch { "en" => 0, "ja" => 1, "ko" => 2, _ => -1 };
        if (Application.Current == null) return;
        foreach (string key in Translations.Keys)
            Application.Current.Resources[key] = T(key);
    }

    public static string T(string text) =>
        column >= 0 && Translations.TryGetValue(text, out var values) ? values[column] : text;

    public static string F(string key, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, T(key), values);
}
