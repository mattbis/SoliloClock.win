using System;
using System.Collections.Generic;
using System.Linq;

namespace SoliloClock.Services;

/// <summary>
/// Whether a local wall-clock minute falls inside the quiet-hours window. The
/// window may cross midnight (22:00–07:00); equal start and end mean no quiet
/// period rather than all day.
/// </summary>
public static class QuietHours
{
    public const int LastHalfHour = 23 * 60 + 30;

    public static bool IsQuiet(int minuteOfDay, int startMinutes, int endMinutes)
    {
        if (startMinutes == endMinutes)
        {
            return false;
        }

        var minute = Math.Clamp(minuteOfDay, 0, 1439);
        var start = SnapToHalfHour(startMinutes);
        var end = SnapToHalfHour(endMinutes);

        return start < end
            ? minute >= start && minute < end
            : minute >= start || minute < end;
    }

    public static int SnapToHalfHour(int minutes)
    {
        var snapped = (int)Math.Round(minutes / 30.0, MidpointRounding.AwayFromZero) * 30;
        return Math.Clamp(snapped, 0, LastHalfHour);
    }
}

/// <summary>Break-reminder intervals the settings dialog offers.</summary>
public static class BreakReminderIntervals
{
    public const int DefaultMinutes = 90;

    public static IReadOnlyList<int> Supported { get; } = new[] { 30, 60, 90, 120 };

    public static bool IsSupported(int minutes) => Supported.Contains(minutes);
}
