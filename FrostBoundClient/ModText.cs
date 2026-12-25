global using ModText = FrostBound.ModTranslations;
using System.Text.Json;
using Il2Cpp;

namespace FrostBound;

internal static class ModTranslations
{
    static readonly Dictionary<string, Dictionary<string, string>> catalogs =
        new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> english = Load("English");

    static Dictionary<string, string> Load(string language)
    {
        using var stream = typeof(ModTranslations).Assembly
            .GetManifestResourceStream($"FrostBound.Localization.{language}.json");
        var entries = JsonSerializer.Deserialize<Dictionary<string, string>>(stream!)!;
        catalogs.Add(language, entries);
        return entries;
    }

    static ModTranslations()
    {
        Load("Turkish");
        Load("German");
        Load("Russian");
        catalogs.Add("French (France)", Load("French"));
    }

    // Resolve only at the UI boundary. Transport errors and peer messages stay language-neutral.
    internal static string Get(string key) => Resolve(key, Localization.Language);

    internal static string Resolve(string key, string? language)
    {
        if (language != null && catalogs.TryGetValue(language, out var entries)
            && entries.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
            return value;
        return english.GetValueOrDefault(key, key);
    }

    internal static string Format(string key, object value) => string.Format(Get(key), value);

    // Only the mod's registered IDs belong in the game's global localization hook.
    internal static bool IsGameKey(string key) =>
        (key.StartsWith("GAMEPLAY_", StringComparison.Ordinal) ||
         key.StartsWith("SC_Settings_", StringComparison.Ordinal)) && english.ContainsKey(key);
}
