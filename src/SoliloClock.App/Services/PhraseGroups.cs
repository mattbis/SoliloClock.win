using System;
using System.Collections.Generic;
using System.Linq;
using SoliloClock.Models;

namespace SoliloClock.Services;

/// <summary>One user-facing switch covering one or more phrase categories.</summary>
public sealed record PhraseGroup(string Id, IReadOnlyList<PhraseCategory> Categories);

/// <summary>
/// Maps the settings dialog's category switches onto catalog categories.
/// Time-of-day categories move together so the dialog stays small.
/// </summary>
public static class PhraseGroups
{
    public const string Computer = "computer";
    public const string Daytime = "daytime";
    public const string Break = "break";
    public const string Fortune = "fortune";
    public const string Rare = "rare";
    public const string User = "user";

    public static IReadOnlyList<PhraseGroup> All { get; } = new[]
    {
        new PhraseGroup(Computer, new[] { PhraseCategory.Computer }),
        new PhraseGroup(
            Daytime,
            new[]
            {
                PhraseCategory.Morning,
                PhraseCategory.Afternoon,
                PhraseCategory.Evening,
                PhraseCategory.LateNight,
            }),
        new PhraseGroup(Break, new[] { PhraseCategory.Break }),
        new PhraseGroup(Fortune, new[] { PhraseCategory.Fortune }),
        new PhraseGroup(Rare, new[] { PhraseCategory.Rare, PhraseCategory.Seasonal }),
        new PhraseGroup(User, new[] { PhraseCategory.User }),
    };

    public static bool IsKnown(string? id) =>
        !string.IsNullOrWhiteSpace(id)
        && All.Any(group => string.Equals(group.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

    public static HashSet<PhraseCategory> Enabled(IEnumerable<string>? disabledIds)
    {
        var disabled = new HashSet<string>(
            disabledIds ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);

        var enabled = new HashSet<PhraseCategory>();
        foreach (var group in All)
        {
            if (disabled.Contains(group.Id))
            {
                continue;
            }

            foreach (var category in group.Categories)
            {
                enabled.Add(category);
            }
        }

        return enabled;
    }
}

/// <summary>
/// Rare and seasonal lines exist in every catalog but should feel like a find,
/// so they are offered only on a small share of scheduled announcements.
/// </summary>
public static class RarePhrasePolicy
{
    public const int Percent = 5;

    public static bool Include(int roll) => roll >= 0 && roll < Percent;
}
