using SoliloClock.Services;
using Xunit;

namespace SoliloClock.Tests;

public sealed class QuietHoursTests
{
    [Theory]
    [InlineData(22 * 60, 22 * 60, 7 * 60, true)]
    [InlineData(23 * 60 + 59, 22 * 60, 7 * 60, true)]
    [InlineData(0, 22 * 60, 7 * 60, true)]
    [InlineData(6 * 60 + 59, 22 * 60, 7 * 60, true)]
    [InlineData(7 * 60, 22 * 60, 7 * 60, false)]
    [InlineData(12 * 60, 22 * 60, 7 * 60, false)]
    [InlineData(21 * 60 + 59, 22 * 60, 7 * 60, false)]
    public void WindowCrossingMidnight_ContainsTheRightMinutes(
        int minute,
        int start,
        int end,
        bool expected) =>
        Assert.Equal(expected, QuietHours.IsQuiet(minute, start, end));

    [Theory]
    [InlineData(9 * 60, 8 * 60, 17 * 60, true)]
    [InlineData(8 * 60, 8 * 60, 17 * 60, true)]
    [InlineData(17 * 60, 8 * 60, 17 * 60, false)]
    [InlineData(7 * 60 + 59, 8 * 60, 17 * 60, false)]
    public void WindowInsideOneDay_ContainsTheRightMinutes(
        int minute,
        int start,
        int end,
        bool expected) =>
        Assert.Equal(expected, QuietHours.IsQuiet(minute, start, end));

    [Fact]
    public void EqualStartAndEndMeansNoQuietPeriod() =>
        Assert.False(QuietHours.IsQuiet(22 * 60, 22 * 60, 22 * 60));

    [Theory]
    [InlineData(-10, 0)]
    [InlineData(14, 0)]
    [InlineData(16, 30)]
    [InlineData(1439, 1410)]
    public void SnapToHalfHour_RoundsAndClamps(int input, int expected) =>
        Assert.Equal(expected, QuietHours.SnapToHalfHour(input));

    [Fact]
    public void BreakReminderIntervals_OnlyAcceptTheOfferedValues()
    {
        Assert.True(BreakReminderIntervals.IsSupported(30));
        Assert.True(BreakReminderIntervals.IsSupported(120));
        Assert.False(BreakReminderIntervals.IsSupported(45));
        Assert.False(BreakReminderIntervals.IsSupported(0));
    }
}
