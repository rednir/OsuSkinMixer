namespace OsuSkinMixer.Statics;

using System.IO;
using System.Text.Json;

public static class Localisation
{
    public const string LANG_AUTO = "auto";
    public const string LANG_ZH_CN = "zh_CN";
    public const string LANG_EN = "en";

    public static string Tr(string message)
        => string.IsNullOrEmpty(message) ? message : TranslationServer.Translate(message);

    public static string ResolveLocale(string languagePreference)
    {
        if (languagePreference == LANG_ZH_CN)
            return LANG_ZH_CN;

        if (languagePreference == LANG_EN)
            return LANG_EN;

        string osLocale = OS.GetLocale() ?? string.Empty;
        return osLocale.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? LANG_ZH_CN : LANG_EN;
    }

    public static void InitialiseEarly()
    {
        string languagePref = Settings.Content?.Language;
        if (string.IsNullOrWhiteSpace(languagePref) && File.Exists(Settings.SettingsFilePath))
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Settings.SettingsFilePath));
                if (doc.RootElement.TryGetProperty("language", out JsonElement langElem) && langElem.ValueKind == JsonValueKind.String)
                    languagePref = langElem.GetString();
            }
            catch
            {
                // Fallback to OS locale if settings.json cannot be parsed yet.
            }
        }

        ApplyLocale(languagePref);
    }

    public static void ApplyLocale(string languagePreference = null)
    {
        string pref = languagePreference ?? Settings.Content?.Language ?? LANG_AUTO;
        string targetLocale = ResolveLocale(pref);
        if (TranslationServer.GetLocale() != targetLocale)
            TranslationServer.SetLocale(targetLocale);
    }
}
