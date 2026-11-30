using System;
using System.Collections.Generic;

namespace SoliloClock.Services;

/// <summary>Stress applied to the whole utterance; maps to an SSML emphasis level.</summary>
public enum SpeechEmphasis
{
    None,
    Moderate,
    Strong,
}

/// <summary>One named delivery preset: rate, volume, pitch and emphasis together.</summary>
public sealed record VoiceCharacter(
    string Id,
    string NameKey,
    int Rate,
    int Volume,
    int Pitch,
    SpeechEmphasis Emphasis);

/// <summary>
/// Named voice-character presets. They are cosmetic: the clock announces the
/// same correct time whichever is chosen. Fine-grained values still live in
/// settings, and any manual change marks the delivery as custom.
/// </summary>
public static class VoiceCharacters
{
    /// <summary>
    /// Stored when the delivery no longer matches a preset, so the tray shows no
    /// checkmark rather than pretending a preset is still active.
    /// </summary>
    public const string CustomId = "custom";

    public static IReadOnlyList<VoiceCharacter> All { get; } = new[]
    {
        new VoiceCharacter("normal", LocalizationKeys.VoiceCharacterNormal, 0, 100, 0, SpeechEmphasis.None),
        new VoiceCharacter("brisk", LocalizationKeys.VoiceCharacterBrisk, 4, 100, 1, SpeechEmphasis.None),
        new VoiceCharacter("slow", LocalizationKeys.VoiceCharacterSlow, -4, 100, 0, SpeechEmphasis.None),
        new VoiceCharacter("verySlow", LocalizationKeys.VoiceCharacterVerySlow, -8, 100, -1, SpeechEmphasis.None),
        new VoiceCharacter("glacialRobot", LocalizationKeys.VoiceCharacterGlacialRobot, -6, 90, -4, SpeechEmphasis.None),
        new VoiceCharacter("excitedAnnouncer", LocalizationKeys.VoiceCharacterExcitedAnnouncer, 5, 100, 4, SpeechEmphasis.Strong),
        new VoiceCharacter("sleepy", LocalizationKeys.VoiceCharacterSleepy, -5, 45, -2, SpeechEmphasis.None),
    };

    public static VoiceCharacter Normal => All[0];

    /// <summary>The preset with this id, or null for an unknown id or <see cref="CustomId"/>.</summary>
    public static VoiceCharacter? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        foreach (var character in All)
        {
            if (string.Equals(character.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return character;
            }
        }

        return null;
    }

    /// <summary>Keeps a known preset or "custom"; anything else becomes the normal preset.</summary>
    public static string NormalizeId(string? id) =>
        string.Equals(id, CustomId, StringComparison.OrdinalIgnoreCase)
            ? CustomId
            : Find(id)?.Id ?? Normal.Id;

    /// <summary>The preset whose four values match exactly, or null for a custom delivery.</summary>
    public static VoiceCharacter? Match(int rate, int volume, int pitch, SpeechEmphasis emphasis)
    {
        foreach (var character in All)
        {
            if (character.Rate == rate &&
                character.Volume == volume &&
                character.Pitch == pitch &&
                character.Emphasis == emphasis)
            {
                return character;
            }
        }

        return null;
    }

    public static bool TryParseEmphasis(string? value, out SpeechEmphasis emphasis)
    {
        emphasis = SpeechEmphasis.None;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Enum.TryParse(value, ignoreCase: true, out emphasis) &&
            Enum.IsDefined(typeof(SpeechEmphasis), emphasis);
    }

    public static SpeechEmphasis ParseEmphasis(string? value) =>
        TryParseEmphasis(value, out var emphasis) ? emphasis : SpeechEmphasis.None;

    public static string ToName(SpeechEmphasis emphasis) => emphasis switch
    {
        SpeechEmphasis.Strong => "strong",
        SpeechEmphasis.Moderate => "moderate",
        _ => "none",
    };
}
