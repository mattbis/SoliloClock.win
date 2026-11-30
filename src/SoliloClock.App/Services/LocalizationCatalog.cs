using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SoliloClock.Services;

public sealed record LocalizationLoadResult(
    IReadOnlyDictionary<string, string> Strings,
    IReadOnlyList<string> Diagnostics,
    bool UsedFallback,
    string Locale,
    string RequestedLocale);

/// <summary>
/// Loads <c>Resources/Localization/&lt;locale&gt;.json</c>. English is always
/// loaded first and the requested locale is layered on top, so a partial
/// translation keeps the reviewed English wording for keys it has not covered
/// instead of showing blanks.
/// </summary>
public static class LocalizationCatalog
{
    public const string FallbackLocale = "en-GB";
    private const int MaxDiagnostics = 25;

    public static string DefaultDirectory =>
        Path.Combine(AppContext.BaseDirectory, "Resources", "Localization");

    public static LocalizationLoadResult LoadDefault() => Load(DefaultDirectory, FallbackLocale);

    public static UiText CreateUiText(string? locale) =>
        CreateUiText(DefaultDirectory, locale, requestedLocale: null);

    public static UiText CreateUiText(string? locale, string? requestedLocale) =>
        CreateUiText(DefaultDirectory, locale, requestedLocale);

    public static UiText CreateUiText(string directory, string? locale, string? requestedLocale = null)
    {
        var result = Load(directory, locale);
        var requested = LocaleRegistry.NormalizeTag(requestedLocale ?? result.RequestedLocale);
        var culture = LocalizationCulture.Create(result.Locale);

        // UsedFallback means "the interface is not in the language you asked
        // for", which also covers an automatic request whose language differs
        // from the catalog actually loaded (a German Windows, English catalog).
        var usedFallback = result.UsedFallback
            || !LocaleRegistry.SharesLanguage(requested, result.Locale);

        return new UiText(
            result.Locale,
            requested,
            culture,
            result.Strings,
            usedFallback,
            result.Diagnostics);
    }

    public static LocalizationLoadResult Load(string directory, string? locale)
    {
        var diagnostics = new List<string>();
        var requested = LocaleRegistry.NormalizeTag(locale);
        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
        var usedFallback = false;
        var allowBundled = BundledResource.IsSameDirectory(directory, DefaultDirectory);

        ReadCatalog(Path.Combine(directory, FallbackLocale + ".json"), allowBundled, strings, diagnostics);

        if (!string.Equals(requested, FallbackLocale, StringComparison.OrdinalIgnoreCase))
        {
            var path = Path.Combine(directory, requested + ".json");
            var localized = new Dictionary<string, string>(StringComparer.Ordinal);
            if (ReadCatalog(path, allowBundled, localized, diagnostics))
            {
                foreach (var pair in localized)
                {
                    strings[pair.Key] = pair.Value;
                }
            }
            else
            {
                usedFallback = true;
                AddDiagnostic(diagnostics, $"No interface strings for '{requested}'; using {FallbackLocale}.");
            }
        }

        return new LocalizationLoadResult(
            strings,
            diagnostics,
            usedFallback,
            usedFallback ? FallbackLocale : requested,
            requested);
    }

    private static bool ReadCatalog(
        string path,
        bool allowBundled,
        IDictionary<string, string> target,
        ICollection<string> diagnostics)
    {
        var fileName = Path.GetFileName(path);

        if (!TryReadText(path, allowBundled, out var json))
        {
            AddDiagnostic(diagnostics, $"Localization file '{fileName}' is missing.");
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("strings", out var entries) ||
                entries.ValueKind != JsonValueKind.Object)
            {
                AddDiagnostic(diagnostics, $"{fileName} is not a valid localization catalog.");
                return false;
            }

            var skipped = 0;
            foreach (var entry in entries.EnumerateObject())
            {
                var value = entry.Value.ValueKind == JsonValueKind.String
                    ? entry.Value.GetString()
                    : null;

                if (string.IsNullOrWhiteSpace(value))
                {
                    skipped++;
                    AddDiagnostic(diagnostics, $"{fileName}: '{entry.Name}' has no text.");
                    continue;
                }

                target[entry.Name] = value!;
            }

            if (skipped > 0)
            {
                AddDiagnostic(diagnostics, $"{skipped} empty UI string(s) skipped in {fileName}.");
            }

            return true;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            AddDiagnostic(diagnostics, $"Could not read {fileName}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loose files next to the exe win so a translation can be corrected without a
    /// rebuild; the embedded copy is the fallback that keeps a single-file exe whole.
    /// </summary>
    private static bool TryReadText(string path, bool allowBundled, out string json)
    {
        if (File.Exists(path))
        {
            try
            {
                json = File.ReadAllText(path);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                json = string.Empty;
                return false;
            }
        }

        if (allowBundled && BundledResource.TryRead("Localization/" + Path.GetFileName(path), out json))
        {
            return true;
        }

        json = string.Empty;
        return false;
    }

    private static void AddDiagnostic(ICollection<string> diagnostics, string message)
    {
        if (diagnostics.Count < MaxDiagnostics)
        {
            diagnostics.Add(message);
        }
    }
}
