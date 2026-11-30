using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace SoliloClock.Services;

/// <summary>
/// Catalogs are copied beside the exe for development and embedded for
/// distribution, because a single-file publish is one exe with no loose JSON.
/// </summary>
internal static class BundledResource
{
    private const string Prefix = "SoliloClock.Resources.";

    private static readonly Assembly Assembly = typeof(BundledResource).Assembly;

    /// <summary>Reads <c>Phrases/en-GB.json</c> (or any bundled relative path) from the assembly.</summary>
    public static bool TryRead(string relativePath, out string text)
    {
        var name = Prefix + relativePath.Replace('/', '.').Replace('\\', '.');

        using var stream = Assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            text = string.Empty;
            return false;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        text = reader.ReadToEnd();
        return true;
    }

    public static bool IsSameDirectory(string left, string right)
    {
        static string Normalize(string path) =>
            Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        try
        {
            return string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }
}
