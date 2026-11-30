using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoliloClock.Models;
using SoliloClock.Services;
using SoliloClock.ViewModels;
using Xunit;

namespace SoliloClock.Tests;

/// <summary>
/// Voice character is cosmetic but must still be honest: presets map to the
/// persisted delivery values, SSML never carries catalog markup, and a rejected
/// SSML utterance falls back to plain speech instead of silence.
/// </summary>
public sealed class VoiceCharacterTests : IDisposable
{
    private static readonly DateTimeOffset Startup = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly string _directory;
    private readonly FakeSpeechEngine _speech = new();

    public VoiceCharacterTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "soliloclock-voice-" + Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void Presets_HaveUniqueIdsResolvableNamesAndSaneValues()
    {
        var catalog = LocalizationCatalog.LoadDefault();

        Assert.Equal(
            VoiceCharacters.All.Count,
            VoiceCharacters.All.Select(character => character.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var character in VoiceCharacters.All)
        {
            Assert.InRange(character.Rate, -10, 10);
            Assert.InRange(character.Volume, 0, 100);
            Assert.InRange(character.Pitch, -10, 10);
            Assert.False(string.IsNullOrWhiteSpace(catalog.Strings[character.NameKey]));
            Assert.Same(character, VoiceCharacters.Match(
                character.Rate,
                character.Volume,
                character.Pitch,
                character.Emphasis));
        }
    }

    [Fact]
    public void NormalPreset_IsNeutralAndUsesPlainText()
    {
        var options = Delivery("normal");

        Assert.Equal(0, VoiceCharacters.Normal.Rate);
        Assert.Equal(0, VoiceCharacters.Normal.Pitch);
        Assert.Equal(SpeechEmphasis.None, VoiceCharacters.Normal.Emphasis);
        Assert.False(SpeechSsml.IsNeeded(options));
    }

    [Fact]
    public void Ssml_EscapesCatalogTextBeforeWrappingIt()
    {
        var ssml = SpeechSsml.Build(
            "<break time=\"5s\"/> 5 < 6 & \"quoted\" it's",
            Delivery("excitedAnnouncer"));

        Assert.Contains("<prosody pitch=\"+40%\">", ssml, StringComparison.Ordinal);
        Assert.Contains("<emphasis level=\"strong\">", ssml, StringComparison.Ordinal);
        Assert.Contains(
            "&lt;break time=&quot;5s&quot;/&gt; 5 &lt; 6 &amp; &quot;quoted&quot; it&apos;s",
            ssml,
            StringComparison.Ordinal);
        // No markup from the sentence survives: every remaining angle bracket
        // belongs to the wrapper built here.
        Assert.DoesNotContain("<break", ssml, StringComparison.Ordinal);
        Assert.Equal(6, ssml.Count(character => character == '<'));
        Assert.Equal(6, ssml.Count(character => character == '>'));
    }

    [Fact]
    public void Ssml_FormatsNegativePitchAndModerateEmphasis()
    {
        var ssml = SpeechSsml.Build(
            "Hallo",
            new SpeechOptions(0, 100, null, -3, SpeechEmphasis.Moderate));

        Assert.Contains("<prosody pitch=\"-30%\">", ssml, StringComparison.Ordinal);
        Assert.Contains("<emphasis level=\"moderate\">", ssml, StringComparison.Ordinal);
    }

    [Fact]
    public void Ssml_OmitsProsodyAndEmphasisForANeutralDelivery()
    {
        var ssml = SpeechSsml.Build("Plain text", new SpeechOptions(4, 80, "Some voice"));

        Assert.DoesNotContain("prosody", ssml, StringComparison.Ordinal);
        Assert.DoesNotContain("emphasis", ssml, StringComparison.Ordinal);
        Assert.Contains("Plain text", ssml, StringComparison.Ordinal);
    }

    [Fact]
    public void NormalizeId_KeepsCustomAndFallsBackToNormal()
    {
        Assert.Equal("custom", VoiceCharacters.NormalizeId("CUSTOM"));
        Assert.Equal("normal", VoiceCharacters.NormalizeId("nonexistent"));
        Assert.Equal("normal", VoiceCharacters.NormalizeId(null));
        Assert.Equal("verySlow", VoiceCharacters.NormalizeId("veryslow"));
    }

    [Fact]
    public void SettingsNormalization_ClampsPitchAndRepairsEmphasisAndPreset()
    {
        var normalized = SettingsService.Normalize(new AppSettings
        {
            SpeechPitch = 40,
            SpeechEmphasis = "shouty",
            VoiceCharacter = "nonexistent",
        });

        Assert.Equal(10, normalized.SpeechPitch);
        Assert.Equal("none", normalized.SpeechEmphasis);
        Assert.Equal("normal", normalized.VoiceCharacter);

        var custom = SettingsService.Normalize(new AppSettings
        {
            SpeechPitch = -40,
            SpeechEmphasis = "Strong",
            VoiceCharacter = "custom",
        });

        Assert.Equal(-10, custom.SpeechPitch);
        Assert.Equal("strong", custom.SpeechEmphasis);
        Assert.Equal("custom", custom.VoiceCharacter);
    }

    [Fact]
    public void SetVoiceCharacter_AppliesEveryDeliveryValue_AndTestVoiceUsesThem()
    {
        using var viewModel = CreateViewModel();

        viewModel.SetVoiceCharacter("excitedAnnouncer");

        Assert.Equal("excitedAnnouncer", viewModel.VoiceCharacterId);
        Assert.Equal(5, viewModel.SpeechRate);
        Assert.Equal(100, viewModel.SpeechVolume);
        Assert.Equal(4, viewModel.SpeechPitch);
        Assert.Equal(2, viewModel.EmphasisIndex);
        Assert.Equal(
            LocalizationCatalog.CreateUiText("en-GB")[LocalizationKeys.VoiceCharacterExcitedAnnouncer],
            viewModel.VoiceCharacterName);

        viewModel.TestVoice();

        var options = Assert.IsType<SpeechOptions>(_speech.LastOptions);
        Assert.Equal(5, options.Rate);
        Assert.Equal(4, options.Pitch);
        Assert.Equal(SpeechEmphasis.Strong, options.Emphasis);
    }

    [Fact]
    public void ManualChange_MarksTheDeliveryCustom_AndMatchingThePresetRestoresIt()
    {
        using var viewModel = CreateViewModel();

        viewModel.SetVoiceCharacter("brisk");
        Assert.Equal("brisk", viewModel.VoiceCharacterId);

        viewModel.SpeechRate = 1;
        Assert.Equal(VoiceCharacters.CustomId, viewModel.VoiceCharacterId);

        viewModel.SpeechRate = 4;
        viewModel.SpeechPitch = 1;
        viewModel.EmphasisIndex = 0;
        viewModel.SpeechVolume = 100;

        Assert.Equal("brisk", viewModel.VoiceCharacterId);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A leftover temp directory must not fail the test run.
        }
    }

    private static SpeechOptions Delivery(string characterId)
    {
        var character = Assert.IsType<VoiceCharacter>(VoiceCharacters.Find(characterId));
        return new SpeechOptions(
            character.Rate,
            character.Volume,
            null,
            character.Pitch,
            character.Emphasis);
    }

    private MainViewModel CreateViewModel()
    {
        var catalog = PhraseCatalog.Load(
            Path.Combine(AppContext.BaseDirectory, "Phrases"),
            "en-GB");

        return new MainViewModel(
            new SettingsService(_directory),
            new AppSettings(),
            _speech,
            new PhraseSelector(catalog.Phrases),
            new FakeClock(Startup),
            catalog,
            LocalizationCatalog.CreateUiText("en-GB"),
            TimeFormatterFactory.Resolve("en-GB"));
    }

    private sealed class FakeSpeechEngine : ISpeechEngine
    {
        public bool IsAvailable => true;

        public string? UnavailableReason => null;

        public IReadOnlyList<VoiceOption> Voices { get; } = new[]
        {
            new VoiceOption("Microsoft Hazel Desktop", "en-GB"),
        };

        public string? SelectedVoice { get; private set; }

        public SpeechOptions? LastOptions { get; private set; }

        public event EventHandler<string>? SpeechFailed
        {
            add { }
            remove { }
        }

        public bool TrySelectVoice(string? voiceName)
        {
            SelectedVoice = voiceName;
            return true;
        }

        public void Speak(string text, SpeechOptions options) => LastOptions = options;

        public void Stop()
        {
        }

        public void Dispose()
        {
        }
    }
}
