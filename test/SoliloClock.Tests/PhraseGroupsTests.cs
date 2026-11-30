using System;
using System.Linq;
using SoliloClock.Models;
using SoliloClock.Services;
using Xunit;

namespace SoliloClock.Tests;

public sealed class PhraseGroupsTests
{
    [Fact]
    public void EmptyDisabledList_EnablesEveryCategory()
    {
        var enabled = PhraseGroups.Enabled(Array.Empty<string>());

        Assert.Equal(Enum.GetValues<PhraseCategory>().Length, enabled.Count);
    }

    [Fact]
    public void DisablingDaytime_RemovesAllFourPartsOfDay()
    {
        var enabled = PhraseGroups.Enabled(new[] { PhraseGroups.Daytime });

        Assert.DoesNotContain(PhraseCategory.Morning, enabled);
        Assert.DoesNotContain(PhraseCategory.Afternoon, enabled);
        Assert.DoesNotContain(PhraseCategory.Evening, enabled);
        Assert.DoesNotContain(PhraseCategory.LateNight, enabled);
        Assert.Contains(PhraseCategory.Computer, enabled);
        Assert.Contains(PhraseCategory.Break, enabled);
    }

    [Fact]
    public void DisablingRare_AlsoRemovesSeasonal()
    {
        var enabled = PhraseGroups.Enabled(new[] { PhraseGroups.Rare });

        Assert.DoesNotContain(PhraseCategory.Rare, enabled);
        Assert.DoesNotContain(PhraseCategory.Seasonal, enabled);
        Assert.Contains(PhraseCategory.User, enabled);
    }

    [Fact]
    public void UnknownGroupIds_AreIgnoredWhenEnabling()
    {
        var enabled = PhraseGroups.Enabled(new[] { "nonsense" });

        Assert.Equal(Enum.GetValues<PhraseCategory>().Length, enabled.Count);
        Assert.False(PhraseGroups.IsKnown("nonsense"));
        Assert.True(PhraseGroups.IsKnown(" RARE "));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(99, false)]
    [InlineData(-1, false)]
    public void RarePolicy_OffersRareLinesOnAFewRollsOnly(int roll, bool expected) =>
        Assert.Equal(expected, RarePhrasePolicy.Include(roll));

    [Fact]
    public void EveryCategoryBelongsToExactlyOneGroup() =>
        Assert.Equal(
            Enum.GetValues<PhraseCategory>().OrderBy(category => category),
            PhraseGroups.All.SelectMany(group => group.Categories).OrderBy(category => category));
}
