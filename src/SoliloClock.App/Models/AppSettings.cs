using System;
using System.Collections.Generic;

namespace SoliloClock.Models;

/// <summary>
/// User settings persisted as JSON under %APPDATA%\SoliloClock\settings.json.
/// Unknown JSON fields are ignored; invalid values are normalized on load.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// Settings schema version, used for one-off migrations. Zero means a file
    /// written before any migration was tracked; <see cref="SettingsService.Load"/>
    /// stamps it after migrating.
    /// </summary>
    public int Version { get; set; }


    public int IntervalMinutes { get; set; } = 15;

    /// <summary>
    /// Wall-clock moment at which the 45-minute cadence was selected. 45-minute
    /// announcements are every 45 elapsed minutes from this anchor, not aligned
    /// to the hour.
    /// </summary>
    public DateTimeOffset? Anchor45 { get; set; }

    public bool Muted { get; set; }

    public string Theme { get; set; } = "pink";

    public double WindowOpacity { get; set; } = 0.92;

    public bool AlwaysOnTop { get; set; }

    public bool ReducedMotion { get; set; }

    public bool Use24Hour { get; set; }

    public bool UseNaturalTime { get; set; } = true;

    /// <summary>Default chance of a joke, low enough that the catalog lasts.</summary>
    public const int DefaultJokePercent = 10;

    /// <summary>Percentage of scheduled announcements that may include a joke.</summary>
    public int JokePercent { get; set; } = DefaultJokePercent;

    public string Tone { get; set; } = "cheeky";

    public bool FamilyFriendly { get; set; } = true;

    /// <summary>
    /// BCP-47 tag for the interface language. Null follows the Windows display
    /// language, so the app needs no setup; set a tag to override it for testing
    /// or to work in another language.
    /// </summary>
    public string? UiLanguage { get; set; }

    /// <summary>
    /// BCP-47 tag for spoken announcements. Null follows <see cref="UiLanguage"/>,
    /// so UI and speech can differ when a voice or grammar is only available in
    /// another language.
    /// </summary>
    public string? SpeechLanguage { get; set; }

    /// <summary>Installed SAPI voice name; null means the system default voice.</summary>
    public string? SpeechVoice { get; set; }

    public int SpeechRate { get; set; }

    public int SpeechVolume { get; set; } = 100;

    /// <summary>Pitch shift in -10..10 steps of 10%, delivered through escaped SSML.</summary>
    public int SpeechPitch { get; set; }

    /// <summary>SSML emphasis for the whole utterance: none, moderate or strong.</summary>
    public string SpeechEmphasis { get; set; } = "none";

    /// <summary>Chosen voice-character preset id, or "custom" after a manual change.</summary>
    public string VoiceCharacter { get; set; } = "normal";

    /// <summary>Jitter rate and pitch slightly per announcement so repeats differ.</summary>
    public bool SpeechVariation { get; set; }

    /// <summary>Silence scheduled speech inside the quiet-hours window.</summary>
    public bool QuietHoursEnabled { get; set; }

    /// <summary>Start of quiet hours as minutes after midnight, snapped to 30.</summary>
    public int QuietStartMinutes { get; set; } = 22 * 60;

    /// <summary>End of quiet hours as minutes after midnight, snapped to 30.</summary>
    public int QuietEndMinutes { get; set; } = 7 * 60;

    /// <summary>Opt-in break reminders during a continuous app session.</summary>
    public bool BreakRemindersEnabled { get; set; }

    /// <summary>Minutes between break reminders while the app stays open.</summary>
    public int BreakReminderMinutes { get; set; } = 90;

    /// <summary>Phrase groups the user has switched off; empty means everything.</summary>
    public List<string> DisabledPhraseGroups { get; set; } = new();

    /// <summary>Play a short system chime before scheduled speech.</summary>
    public bool ChimeEnabled { get; set; }

    /// <summary>Register Ctrl+Alt+S as a global Speak now shortcut.</summary>
    public bool HotkeyEnabled { get; set; }

    public bool CloseToTrayExplained { get; set; }

    public DateTimeOffset? LastSpokenAt { get; set; }
}
