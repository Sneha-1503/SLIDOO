using System;
using System.Collections.Generic;
using Slidoo;

class Program
{
    static int checks;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }
    static void Main()
    {
        Check(GameLanguage.Code == "en", "New installation defaults to English");
        int changes = 0;
        GameLanguage.Changed += () => changes++;
        foreach (string code in LanguageCatalog.Codes)
        {
            GameLanguage.Select(code);
            Check(GameLanguage.Code == code, "Selected language must persist");
            Check(!string.IsNullOrWhiteSpace(LanguageCatalog.Translate("Settings", code)), "Every language has settings");
            string image = LanguageCatalog.Translate("Image 12   3/4", code);
            Check(image.Contains("12") && image.Contains("3/4") && !image.Contains("{0}"), "Image progress survives translation");
            Check(LanguageCatalog.Translate("Unlocked 30/30", code).Contains("30/30"), "Unlock progress survives translation");
            Check(LanguageCatalog.Translate("Level 12 / 30", code).Contains("12 / 30"), "Level progress survives translation");
            Check(LanguageCatalog.Translate("PlayerChosenName", code) == "PlayerChosenName", "Unknown text falls back unchanged");
        }
        Check(changes == 6, "Changed event fires only for actual changes");
        GameLanguage.Select("hi-Latn");
        Check(changes == 6, "Duplicate selection does not notify");
        UnityEngine.PlayerPrefs.SetString("SLIDOO_LANGUAGE_v1", "fr");
        Check(GameLanguage.Code == "fr", "Language reads previously persisted preference");
        Check(LanguageCatalog.Translate("SETTINGS", "es") == "Ajustes", "Uppercase authored labels are supported");
        Check(LanguageCatalog.Translate("Image 12   3/4", "de") == "Bild 12   3/4", "Dynamic patterns actually translate");
        Check(LanguageCatalog.Translate("Colored 2/30", "es") == "Coloreadas 2/30", "Separate colored counter translates");
        GameLanguage.Select("unknown");
        Check(GameLanguage.Code == "en", "Invalid preference falls back to English");
        Check(LanguageCatalog.Translate("  Sound  ", "en") == "  Sound  ", "English restores authored text exactly");
        Check(UnityEngine.PlayerPrefs.Saves == 7, "Each changed selection flushes preferences");
        Check(LanguageCatalog.Translate("Play", "hi-Latn") == "Khelo", "Hinglish uses Latin script");
        foreach (string removed in new[] { "hi", "ta", "te", "or", "as", "mni-Mtei", "ur" })
        {
            UnityEngine.PlayerPrefs.SetString("SLIDOO_LANGUAGE_v1", removed);
            Check(GameLanguage.Code == "hi-Latn", "Removed native preference migrates to Hinglish");
        }
        Console.WriteLine($"Passed {checks} localization checks.");
    }
}

namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) { }
    }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public static int Saves;
        public static string GetString(string key, string fallback) => Values.TryGetValue(key, out var value) ? value : fallback;
        public static void SetString(string key, string value) => Values[key] = value;
        public static void Save() { Saves++; }
    }
}
