using System;

namespace SoliloClock.Services;

/// <summary>
/// Builds the SSML used for pitch and emphasis. The utterance text is escaped
/// first and only then wrapped, so a phrase catalog or a localized time string
/// can never inject markup into the spoken output.
/// </summary>
public static class SpeechSsml
{
    private const string SynthesisNamespace = "http://www.w3.org/2001/10/synthesis";

    /// <summary>
    /// SAPI already delivers rate and volume natively, so plain text is used
    /// unless pitch or emphasis actually differs from neutral.
    /// </summary>
    public static bool IsNeeded(SpeechOptions options) =>
        options.Pitch != 0 || options.Emphasis != SpeechEmphasis.None;

    public static string Build(string text, SpeechOptions options)
    {
        var content = Escape(text ?? string.Empty);

        if (options.Emphasis != SpeechEmphasis.None)
        {
            content = $"<emphasis level=\"{EmphasisName(options.Emphasis)}\">{content}</emphasis>";
        }

        var pitch = Math.Clamp(options.Pitch, -10, 10);
        if (pitch != 0)
        {
            content = $"<prosody pitch=\"{FormatPitch(pitch)}\">{content}</prosody>";
        }

        return $"<speak version=\"1.0\" xmlns=\"{SynthesisNamespace}\">{content}</speak>";
    }

    /// <summary>XML-escapes text nodes; apostrophes are escaped too so attributes stay safe.</summary>
    public static string Escape(string text) =>
        text
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&apos;", StringComparison.Ordinal);

    private static string FormatPitch(int pitch) =>
        pitch > 0 ? $"+{pitch * 10}%" : $"{pitch * 10}%";

    private static string EmphasisName(SpeechEmphasis emphasis) => emphasis switch
    {
        SpeechEmphasis.Strong => "strong",
        SpeechEmphasis.Moderate => "moderate",
        _ => "none",
    };
}
