using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SoliloClock.Models;

namespace SoliloClock.Services;

/// <summary>
/// Recovery carries the backup file name, not a finished sentence: the wording
/// is chosen by the view model so it can be localized, and this loader runs
/// before the UI language is known anyway.
/// </summary>
public sealed record SettingsLoadResult(AppSettings Settings, bool Recovered, string? BackupFileName);

/// <summary>
/// Loads and saves settings atomically. A malformed file is preserved with an
/// ".invalid-..." suffix and defaults are used instead of failing to start.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly object _gate = new();
    private readonly string _directory;

    public SettingsService(string? directory = null)
    {
        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SoliloClock");
        FilePath = Path.Combine(_directory, "settings.json");
    }

    public string FilePath { get; }

    public SettingsLoadResult Load()
    {
        lock (_gate)
        {
            if (!File.Exists(FilePath))
            {
                return new SettingsLoadResult(new AppSettings(), false, null);
            }

            try
            {
                var json = File.ReadAllText(FilePath, Encoding.UTF8);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                return new SettingsLoadResult(Normalize(settings), false, null);
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                var backup = TryBackupBrokenFile();
                return new SettingsLoadResult(
                    new AppSettings(),
                    true,
                    backup is null ? null : Path.GetFileName(backup));
            }
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (_gate)
        {
            Directory.CreateDirectory(_directory);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            var tempPath = FilePath + ".tmp";

            File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            if (File.Exists(FilePath))
            {
                try
                {
                    File.Replace(tempPath, FilePath, destinationBackupFileName: null);
                }
                catch (IOException)
                {
                    File.Copy(tempPath, FilePath, overwrite: true);
                    File.Delete(tempPath);
                }
            }
            else
            {
                File.Move(tempPath, FilePath);
            }
        }
    }

    private string? TryBackupBrokenFile()
    {
        try
        {
            var backup = Path.Combine(
                _directory,
                $"settings.invalid-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            File.Copy(FilePath, backup, overwrite: false);
            return backup;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static AppSettings Normalize(AppSettings? settings)
    {
        settings ??= new AppSettings();

        if (!AnnouncementIntervals.IsSupported(settings.IntervalMinutes))
        {
            settings.IntervalMinutes = 15;
        }

        settings.Theme = ThemeCatalog.Get(settings.Theme).Id;

        if (double.IsNaN(settings.WindowOpacity) || double.IsInfinity(settings.WindowOpacity))
        {
            settings.WindowOpacity = 0.92;
        }

        settings.WindowOpacity = Math.Clamp(settings.WindowOpacity, 0.4, 1.0);

        if (settings.Version < 1)
        {
            // 25% was the old default; move only that untouched value to the
            // calmer default so a saved settings file follows the new pacing.
            if (settings.JokePercent == 25)
            {
                settings.JokePercent = AppSettings.DefaultJokePercent;
            }

            settings.Version = 1;
        }

        if (settings.JokePercent is not (0 or 10 or 25 or 50 or 100))
        {
            settings.JokePercent = AppSettings.DefaultJokePercent;
        }

        if (!ContentTones.TryParse(settings.Tone, out var tone))
        {
            tone = ContentTone.Cheeky;
        }

        settings.Tone = ContentTones.ToName(tone);

        settings.SpeechRate = Math.Clamp(settings.SpeechRate, -10, 10);
        settings.SpeechVolume = Math.Clamp(settings.SpeechVolume, 0, 100);
        settings.SpeechPitch = Math.Clamp(settings.SpeechPitch, -10, 10);
        settings.SpeechEmphasis = VoiceCharacters.ToName(
            VoiceCharacters.ParseEmphasis(settings.SpeechEmphasis));
        settings.VoiceCharacter = VoiceCharacters.NormalizeId(settings.VoiceCharacter);

        settings.QuietStartMinutes = QuietHours.SnapToHalfHour(settings.QuietStartMinutes);
        settings.QuietEndMinutes = QuietHours.SnapToHalfHour(settings.QuietEndMinutes);

        if (!BreakReminderIntervals.IsSupported(settings.BreakReminderMinutes))
        {
            settings.BreakReminderMinutes = BreakReminderIntervals.DefaultMinutes;
        }

        settings.DisabledPhraseGroups = (settings.DisabledPhraseGroups ?? new())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim().ToLowerInvariant())
            .Where(PhraseGroups.IsKnown)
            .Distinct()
            .ToList();

        settings.UiLanguage = NormalizeLanguageSetting(settings.UiLanguage);
        settings.SpeechLanguage = NormalizeLanguageSetting(settings.SpeechLanguage);

        return settings;
    }

    /// <summary>
    /// Null, blank or "auto"/"system"/"os" means follow Windows. An unrecognised
    /// tag becomes automatic too, rather than silently pinning English, so a
    /// typo falls back to the user's own language instead of someone else's.
    /// </summary>
    public static string? NormalizeLanguageSetting(string? value)
    {
        if (LocaleResolver.IsAutomatic(value))
        {
            return null;
        }

        return LocaleRegistry.TryNormalizeTag(value);
    }
}
