using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;
using SoliloClock.Models;
using SoliloClock.Services;

namespace SoliloClock.ViewModels;

public sealed record Notification(string Title, string Message);

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly AppSettings _settings;
    private readonly ISpeechEngine _speech;
    private PhraseSelector _selector;
    private readonly IClock _clock;
    private readonly ScheduleCalculator _calculator;
    private readonly AnnouncementSchedule _schedule;
    private UiText _text;
    private TimeFormatterSelection _formatter;
    private PhraseLoadResult _catalog;
    private readonly DateTimeOffset _startedAt;
    private readonly Random _random = new();

    private readonly DispatcherTimer _announcementTimer;
    private readonly DispatcherTimer _uiTimer;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _breakReminderTimer;

    private DateTimeOffset? _nextBreakReminderAt;

    private bool _started;
    private bool _disposed;
    private string _caption = string.Empty;
    private string _status = string.Empty;
    private string _digitalTime = string.Empty;
    private string _nextAnnouncementText = string.Empty;
    private string _themeId = "pink";
    private string _themeDisplayName = "Pink";
    private bool _sparkles = true;
    private bool _glow;
    private bool _isTransparentTheme;

    public MainViewModel(
        SettingsService settingsService,
        AppSettings settings,
        ISpeechEngine speech,
        PhraseSelector selector,
        IClock clock,
        PhraseLoadResult catalog,
        UiText text,
        TimeFormatterSelection formatter)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _speech = speech ?? throw new ArgumentNullException(nameof(speech));
        _selector = selector ?? throw new ArgumentNullException(nameof(selector));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        Strings = new UiStrings(_text);
        _caption = _text[LocalizationKeys.CaptionReady];
        _nextAnnouncementText = _text[LocalizationKeys.StatusNoAnnouncement];
        _calculator = new ScheduleCalculator();
        _schedule = new AnnouncementSchedule(clock, _calculator);
        _startedAt = clock.Now;

        SelectIntervalCommand = new RelayCommand(ExecuteSelectInterval);
        SpeakNowCommand = new RelayCommand(_ => SpeakNow());
        FeelingLuckyCommand = new RelayCommand(_ => SpeakFeelingLucky());
        CycleThemeCommand = new RelayCommand(_ => CycleTheme());
        TestVoiceCommand = new RelayCommand(_ => TestVoice());

        _speech.SpeechFailed += OnSpeechFailed;

        _announcementTimer = new DispatcherTimer(DispatcherPriority.Background);
        _announcementTimer.Tick += OnAnnouncementTimerTick;

        _uiTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _uiTimer.Tick += (_, _) => UpdateLiveTexts();

        _saveTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(700),
        };
        _saveTimer.Tick += (_, _) => SaveNow();

        _breakReminderTimer = new DispatcherTimer(DispatcherPriority.Background);
        _breakReminderTimer.Tick += OnBreakReminderTimerTick;

        if (_settings.SpeechVoice is not null && !_speech.TrySelectVoice(_settings.SpeechVoice))
        {
            _status = _text.Format(LocalizationKeys.StatusSavedVoiceMissing, _settings.SpeechVoice);
            _settings.SpeechVoice = null;
        }

        ApplyTheme(ThemeCatalog.Get(_settings.Theme), save: false);
        _digitalTime = FormatDigital(DateTime.Now);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? StateChanged;

    public event EventHandler<Notification>? NotifyRequested;

    /// <summary>Bindable localized window chrome, replaced when the language changes.</summary>
    public UiStrings Strings { get; private set; }

    public UiText Text => _text;

    public FlowDirection FlowDirection => _text.FlowDirection;

    public XmlLanguage WpfLanguage => _text.WpfLanguage;

    public ICommand SelectIntervalCommand { get; }

    public ICommand SpeakNowCommand { get; }

    public ICommand FeelingLuckyCommand { get; }

    public ICommand CycleThemeCommand { get; }

    public ICommand TestVoiceCommand { get; }

    public AnnouncementInterval Interval => AnnouncementIntervals.FromMinutes(_settings.IntervalMinutes);

    public bool IsInterval15 => _settings.IntervalMinutes == 15;

    public bool IsInterval30 => _settings.IntervalMinutes == 30;

    public bool IsInterval45 => _settings.IntervalMinutes == 45;

    public bool IsInterval60 => _settings.IntervalMinutes == 60;

    public string Caption
    {
        get => _caption;
        private set => SetProperty(ref _caption, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string DigitalTime
    {
        get => _digitalTime;
        private set => SetProperty(ref _digitalTime, value);
    }

    public string NextAnnouncementText
    {
        get => _nextAnnouncementText;
        private set => SetProperty(ref _nextAnnouncementText, value);
    }

    public string ThemeId
    {
        get => _themeId;
        private set => SetProperty(ref _themeId, value);
    }

    public string ThemeDisplayName
    {
        get => _themeDisplayName;
        private set => SetProperty(ref _themeDisplayName, value);
    }

    public bool Sparkles
    {
        get => _sparkles;
        private set => SetProperty(ref _sparkles, value);
    }

    public bool Glow
    {
        get => _glow;
        private set => SetProperty(ref _glow, value);
    }

    public bool IsTransparentTheme
    {
        get => _isTransparentTheme;
        private set
        {
            if (SetProperty(ref _isTransparentTheme, value))
            {
                OnPropertyChanged(nameof(EffectiveWindowOpacity));
            }
        }
    }

    public bool IsMuted
    {
        get => _settings.Muted;
        set
        {
            if (_settings.Muted == value)
            {
                return;
            }

            _settings.Muted = value;
            if (value)
            {
                _speech.Stop();
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(MuteGlyph));
            OnPropertyChanged(nameof(MuteTooltip));
            ScheduleSave();
            RaiseStateChanged();
        }
    }

    public string MuteGlyph => IsMuted ? "\uE74F" : "\uE767";

    public string MuteTooltip => _text[IsMuted ? LocalizationKeys.Unmute : LocalizationKeys.Mute];

    public bool AlwaysOnTop
    {
        get => _settings.AlwaysOnTop;
        set
        {
            if (_settings.AlwaysOnTop == value)
            {
                return;
            }

            _settings.AlwaysOnTop = value;
            OnPropertyChanged();
            ScheduleSave();
            RaiseStateChanged();
        }
    }

    public double WindowOpacity
    {
        get => _settings.WindowOpacity;
        set
        {
            var clamped = Math.Clamp(value, 0.45, 1.0);
            if (Math.Abs(_settings.WindowOpacity - clamped) < 0.001)
            {
                return;
            }

            _settings.WindowOpacity = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(EffectiveWindowOpacity));
            ScheduleSave();
        }
    }

    public double EffectiveWindowOpacity => IsTransparentTheme ? WindowOpacity : 1.0;

    public bool ReducedMotionSetting
    {
        get => _settings.ReducedMotion;
        set
        {
            if (_settings.ReducedMotion == value)
            {
                return;
            }

            _settings.ReducedMotion = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ReducedMotion));
            ScheduleSave();
        }
    }

    /// <summary>Reduced motion is on when requested or when Windows animations are off.</summary>
    public bool ReducedMotion => _settings.ReducedMotion || !SystemParameters.ClientAreaAnimation;

    /// <summary>Joke rates the settings dialog offers, matching SettingsService.</summary>
    public static IReadOnlyList<int> JokeRateOptions { get; } = new[] { 0, 10, 25, 50, 100 };

    public bool Use24Hour
    {
        get => _settings.Use24Hour;
        set
        {
            if (_settings.Use24Hour == value)
            {
                return;
            }

            _settings.Use24Hour = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(QuietStartLabel));
            OnPropertyChanged(nameof(QuietEndLabel));
            DigitalTime = FormatDigital(DateTime.Now);
            UpdateLiveTexts();
            ScheduleSave();
        }
    }

    /// <summary>Natural readings ("quarter past nine") or exact numeric time.</summary>
    public bool UseNaturalTime
    {
        get => _settings.UseNaturalTime;
        set
        {
            if (_settings.UseNaturalTime == value)
            {
                return;
            }

            _settings.UseNaturalTime = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public int JokePercent
    {
        get => _settings.JokePercent;
        set
        {
            var normalized = JokeRateOptions.Contains(value) ? value : AppSettings.DefaultJokePercent;
            if (_settings.JokePercent == normalized)
            {
                return;
            }

            _settings.JokePercent = normalized;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    /// <summary>0 = polite, 1 = cheeky, 2 = unhinged; the settings dialog's radio group.</summary>
    public int ToneIndex
    {
        get => _settings.Tone switch
        {
            "polite" => 0,
            "unhinged" => 2,
            _ => 1,
        };
        set
        {
            var tone = value switch
            {
                0 => ContentTone.Polite,
                2 => ContentTone.Unhinged,
                _ => ContentTone.Cheeky,
            };
            var name = ContentTones.ToName(tone);

            if (string.Equals(_settings.Tone, name, StringComparison.Ordinal))
            {
                return;
            }

            _settings.Tone = name;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool FamilyFriendly
    {
        get => _settings.FamilyFriendly;
        set
        {
            if (_settings.FamilyFriendly == value)
            {
                return;
            }

            _settings.FamilyFriendly = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public int SpeechRate
    {
        get => _settings.SpeechRate;
        set
        {
            var clamped = Math.Clamp(value, -10, 10);
            if (_settings.SpeechRate == clamped)
            {
                return;
            }

            _settings.SpeechRate = clamped;
            OnPropertyChanged();
            SyncVoiceCharacter();
            ScheduleSave();
        }
    }

    public int SpeechVolume
    {
        get => _settings.SpeechVolume;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (_settings.SpeechVolume == clamped)
            {
                return;
            }

            _settings.SpeechVolume = clamped;
            OnPropertyChanged();
            SyncVoiceCharacter();
            ScheduleSave();
        }
    }

    /// <summary>Pitch shift in -10..10 steps of 10%; 0 is neutral.</summary>
    public int SpeechPitch
    {
        get => _settings.SpeechPitch;
        set
        {
            var clamped = Math.Clamp(value, -10, 10);
            if (_settings.SpeechPitch == clamped)
            {
                return;
            }

            _settings.SpeechPitch = clamped;
            OnPropertyChanged();
            SyncVoiceCharacter();
            ScheduleSave();
        }
    }

    /// <summary>0 = none, 1 = moderate, 2 = strong, matching the SSML emphasis levels.</summary>
    public int EmphasisIndex
    {
        get => VoiceCharacters.ParseEmphasis(_settings.SpeechEmphasis) switch
        {
            SpeechEmphasis.Strong => 2,
            SpeechEmphasis.Moderate => 1,
            _ => 0,
        };
        set
        {
            var emphasis = value switch
            {
                2 => SpeechEmphasis.Strong,
                1 => SpeechEmphasis.Moderate,
                _ => SpeechEmphasis.None,
            };
            var name = VoiceCharacters.ToName(emphasis);

            if (string.Equals(_settings.SpeechEmphasis, name, StringComparison.Ordinal))
            {
                return;
            }

            _settings.SpeechEmphasis = name;
            OnPropertyChanged();
            SyncVoiceCharacter();
            ScheduleSave();
        }
    }

    /// <summary>Opt-in jitter so repeated lines do not sound identical.</summary>
    public bool SpeechVariation
    {
        get => _settings.SpeechVariation;
        set
        {
            if (_settings.SpeechVariation == value)
            {
                return;
            }

            _settings.SpeechVariation = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    /// <summary>The active voice-character preset, or "custom" after a manual change.</summary>
    public string VoiceCharacterId => VoiceCharacters.NormalizeId(_settings.VoiceCharacter);

    public string VoiceCharacterName =>
        VoiceCharacters.Find(VoiceCharacterId) is { } character
            ? _text[character.NameKey]
            : _text[LocalizationKeys.VoiceCharacterNormal];

    public bool CategoryComputerEnabled
    {
        get => IsGroupEnabled(PhraseGroups.Computer);
        set => SetGroupEnabled(PhraseGroups.Computer, value, nameof(CategoryComputerEnabled));
    }

    public bool CategoryDaytimeEnabled
    {
        get => IsGroupEnabled(PhraseGroups.Daytime);
        set => SetGroupEnabled(PhraseGroups.Daytime, value, nameof(CategoryDaytimeEnabled));
    }

    public bool CategoryBreakEnabled
    {
        get => IsGroupEnabled(PhraseGroups.Break);
        set => SetGroupEnabled(PhraseGroups.Break, value, nameof(CategoryBreakEnabled));
    }

    public bool CategoryFortuneEnabled
    {
        get => IsGroupEnabled(PhraseGroups.Fortune);
        set => SetGroupEnabled(PhraseGroups.Fortune, value, nameof(CategoryFortuneEnabled));
    }

    public bool CategoryRareEnabled
    {
        get => IsGroupEnabled(PhraseGroups.Rare);
        set => SetGroupEnabled(PhraseGroups.Rare, value, nameof(CategoryRareEnabled));
    }

    public bool CategoryUserEnabled
    {
        get => IsGroupEnabled(PhraseGroups.User);
        set => SetGroupEnabled(PhraseGroups.User, value, nameof(CategoryUserEnabled));
    }

    public bool ChimeEnabled
    {
        get => _settings.ChimeEnabled;
        set
        {
            if (_settings.ChimeEnabled == value)
            {
                return;
            }

            _settings.ChimeEnabled = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool HotkeyEnabled
    {
        get => _settings.HotkeyEnabled;
        set
        {
            if (_settings.HotkeyEnabled == value)
            {
                return;
            }

            _settings.HotkeyEnabled = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool QuietHoursEnabled
    {
        get => _settings.QuietHoursEnabled;
        set
        {
            if (_settings.QuietHoursEnabled == value)
            {
                return;
            }

            _settings.QuietHoursEnabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsQuietNow));
            ScheduleSave();
        }
    }

    /// <summary>Quiet-hours start, snapped to the half hour by the settings service.</summary>
    public int QuietStartMinutes
    {
        get => _settings.QuietStartMinutes;
        set
        {
            var snapped = QuietHours.SnapToHalfHour(value);
            if (_settings.QuietStartMinutes == snapped)
            {
                return;
            }

            _settings.QuietStartMinutes = snapped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(QuietStartLabel));
            OnPropertyChanged(nameof(IsQuietNow));
            ScheduleSave();
        }
    }

    public int QuietEndMinutes
    {
        get => _settings.QuietEndMinutes;
        set
        {
            var snapped = QuietHours.SnapToHalfHour(value);
            if (_settings.QuietEndMinutes == snapped)
            {
                return;
            }

            _settings.QuietEndMinutes = snapped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(QuietEndLabel));
            OnPropertyChanged(nameof(IsQuietNow));
            ScheduleSave();
        }
    }

    public string QuietStartLabel => FormatClockMinutes(QuietStartMinutes);

    public string QuietEndLabel => FormatClockMinutes(QuietEndMinutes);

    public bool IsQuietNow
    {
        get
        {
            if (!_settings.QuietHoursEnabled)
            {
                return false;
            }

            var local = _clock.Now.ToLocalTime();
            return QuietHours.IsQuiet(
                (local.Hour * 60) + local.Minute,
                _settings.QuietStartMinutes,
                _settings.QuietEndMinutes);
        }
    }

    public bool BreakRemindersEnabled
    {
        get => _settings.BreakRemindersEnabled;
        set
        {
            if (_settings.BreakRemindersEnabled == value)
            {
                return;
            }

            _settings.BreakRemindersEnabled = value;
            OnPropertyChanged();
            ScheduleSave();

            if (value)
            {
                ArmBreakReminderTimer(reset: true);
            }
            else
            {
                _breakReminderTimer.Stop();
                _nextBreakReminderAt = null;
            }
        }
    }

    /// <summary>Minutes between break reminders; one of 30, 60, 90 or 120.</summary>
    public int BreakReminderMinutes
    {
        get => _settings.BreakReminderMinutes;
        set
        {
            if (!BreakReminderIntervals.IsSupported(value) || _settings.BreakReminderMinutes == value)
            {
                return;
            }

            _settings.BreakReminderMinutes = value;
            OnPropertyChanged();
            ScheduleSave();

            if (_settings.BreakRemindersEnabled)
            {
                ArmBreakReminderTimer(reset: true);
            }
        }
    }

    public string BreakEvery30 => _text.Format(LocalizationKeys.SettingsBreakEvery, 30);

    public string BreakEvery60 => _text.Format(LocalizationKeys.SettingsBreakEvery, 60);

    public string BreakEvery90 => _text.Format(LocalizationKeys.SettingsBreakEvery, 90);

    public string BreakEvery120 => _text.Format(LocalizationKeys.SettingsBreakEvery, 120);

    public bool ShouldExplainClose => !_settings.CloseToTrayExplained;

    public IReadOnlyList<VoiceOption> Voices => _speech.Voices;

    public string? SelectedVoice => _settings.SpeechVoice;

    /// <summary>Language used for spoken grammar and the phrase catalog.</summary>
    public string AnnouncementLocale =>
        LocaleResolver.ResolveSpeech(_settings.SpeechLanguage, _text.Locale).Locale;

    /// <summary>The shipped interface languages, in rollout order.</summary>
    public IReadOnlyList<LocaleDefinition> ShippedLocales { get; } =
        LocaleRegistry.All.Where(locale => locale.IsShipped).ToList();

    /// <summary>Native name of the Windows display language, shown by the picker.</summary>
    public string SystemLanguageName => LocaleRegistry.GetDisplayName(LocaleResolver.SystemLocale);

    /// <summary>True while the interface follows the Windows language.</summary>
    public bool FollowsSystemLanguage => LocaleResolver.IsAutomatic(_settings.UiLanguage);

    /// <summary>True while announcements follow the interface language.</summary>
    public bool SpeechFollowsUi => LocaleResolver.IsAutomatic(_settings.SpeechLanguage);

    public string? UiLanguageSetting => SettingsService.NormalizeLanguageSetting(_settings.UiLanguage);

    public string? SpeechLanguageSetting => SettingsService.NormalizeLanguageSetting(_settings.SpeechLanguage);

    public string AnnouncementLanguageName => LocaleRegistry.GetDisplayName(AnnouncementLocale);

    /// <summary>True when an installed Windows voice can actually speak the announcement language.</summary>
    public bool HasVoiceForLanguage => VoiceCatalog.SpeaksLanguage(Voices, AnnouncementLocale);

    /// <summary>
    /// The voice used while none is pinned: an installed voice that speaks the
    /// announcement language, or null when only other languages are installed.
    /// Read live from Windows, so a voice installed later is used without a restart.
    /// </summary>
    public string? AutomaticVoice => VoiceCatalog.PreferredFor(Voices, AnnouncementLocale)?.Name;

    /// <summary>The pinned voice, otherwise the language-appropriate automatic one.</summary>
    public string? EffectiveVoice => _settings.SpeechVoice ?? AutomaticVoice;

    public string ShortStatus =>
        _text.Format(LocalizationKeys.StatusShort, ThemeDisplayName, NextAnnouncementText);

    public string? LastSpokenDisplay =>
        _settings.LastSpokenAt is { } last ? last.ToLocalTime().ToString("t") : null;

    public void Start()
    {
        if (_started || _disposed)
        {
            return;
        }

        _started = true;

        if (Interval == AnnouncementInterval.Minutes45 && _settings.Anchor45 is null)
        {
            _settings.Anchor45 = _clock.Now;
            ScheduleSave();
        }

        _schedule.Configure(Interval, _settings.Anchor45);
        ArmAnnouncementTimer();
        ArmBreakReminderTimer(reset: true);
        UpdateLiveTexts();

        var startupNotes = BuildLanguageNotes();
        if (startupNotes.Count > 0)
        {
            Status = string.Join(" ", startupNotes);
        }

        SystemEvents.TimeChanged += OnSystemTimeChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;

        RaiseStateChanged();

        if (!_speech.IsAvailable)
        {
            NotifyRequested?.Invoke(
                this,
                new Notification(
                    _text[LocalizationKeys.NotifySpeechUnavailableTitle],
                    _text[LocalizationKeys.NotifySpeechUnavailableMessage]));
        }
    }

    public void SetWindowVisible(bool visible)
    {
        if (visible)
        {
            UpdateLiveTexts();
            if (!_uiTimer.IsEnabled)
            {
                _uiTimer.Start();
            }
        }
        else
        {
            _uiTimer.Stop();
        }
    }

    public void SelectInterval(AnnouncementInterval interval)
    {
        if (interval == Interval)
        {
            return;
        }

        _settings.IntervalMinutes = (int)interval;
        _settings.Anchor45 = interval == AnnouncementInterval.Minutes45 ? _clock.Now : null;

        _schedule.Configure(interval, _settings.Anchor45);
        NotifyIntervalProperties();
        ArmAnnouncementTimer();
        UpdateLiveTexts();
        ScheduleSave();

        Status = IntervalStatusText();
    }

    /// <summary>
    /// Speaks the time immediately, even when scheduled announcements are muted, and
    /// never adds a phrase: phrases belong to **I'm feeling lucky** and the cadence.
    /// </summary>
    public void SpeakNow() => Speak(includePhrase: false);

    /// <summary>
    /// Speaks the time with a phrase regardless of the scheduled joke rate, so one
    /// can be heard on demand instead of waiting for the cadence.
    /// </summary>
    public void SpeakFeelingLucky() => Speak(includePhrase: true);

    private void Speak(bool includePhrase)
    {
        var local = DateTime.Now;
        var timeText = _formatter.Formatter.Format(local, new TimeFormatOptions(_settings.UseNaturalTime, _settings.Use24Hour));
        var joke = includePhrase ? TrySelectJoke(local, alwaysInclude: true) : null;
        var utterance = joke is null ? timeText : $"{timeText} {joke}";

        Caption = utterance;
        Status = _text[_speech.IsAvailable
            ? LocalizationKeys.StatusSpeakingNow
            : LocalizationKeys.StatusNoVoiceCaption];
        PlayChime();
        _speech.Speak(utterance, CurrentSpeechOptions);
        _settings.LastSpokenAt = _clock.Now;
        ScheduleSave();
    }

    /// <summary>Selects an installed voice, or null for the Windows default.</summary>
    public void SetVoice(string? voiceName)
    {
        if (string.Equals(_settings.SpeechVoice, voiceName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (voiceName is not null && !_speech.TrySelectVoice(voiceName))
        {
            Status = _text.Format(LocalizationKeys.StatusSavedVoiceMissing, voiceName);
            return;
        }

        _settings.SpeechVoice = voiceName;

        // Selecting the automatic option takes effect immediately rather than
        // waiting for the next announcement to switch voices.
        _speech.TrySelectVoice(EffectiveVoice);

        OnPropertyChanged(nameof(SelectedVoice));
        OnPropertyChanged(nameof(AutomaticVoice));
        OnPropertyChanged(nameof(EffectiveVoice));
        ScheduleSave();
        RaiseStateChanged();
    }

    /// <summary>
    /// Applies a voice-character preset: rate, volume, pitch and emphasis are all
    /// set together, so the sliders in settings show exactly what is speaking.
    /// </summary>
    public void SetVoiceCharacter(string characterId)
    {
        if (VoiceCharacters.Find(characterId) is not { } character)
        {
            return;
        }

        _settings.VoiceCharacter = character.Id;
        _settings.SpeechRate = character.Rate;
        _settings.SpeechVolume = character.Volume;
        _settings.SpeechPitch = character.Pitch;
        _settings.SpeechEmphasis = VoiceCharacters.ToName(character.Emphasis);

        NotifyDelivery();
        ScheduleSave();
        RaiseStateChanged();
    }

    /// <summary>Speaks a short sample so a voice can be judged before it is trusted.</summary>
    public void TestVoice()
    {
        if (!_speech.IsAvailable)
        {
            Status = _text[LocalizationKeys.StatusNoVoice];
            return;
        }

        _speech.Speak(_text[LocalizationKeys.VoiceTestSample], CurrentSpeechOptions);
    }

    /// <summary>
    /// Switches the interface language immediately. Null follows the Windows
    /// display language; an explicit tag overrides it.
    /// </summary>
    public void SetUiLanguage(string? languageTag)
    {
        var normalized = SettingsService.NormalizeLanguageSetting(languageTag);
        if (string.Equals(_settings.UiLanguage, normalized, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.UiLanguage = normalized;
        ApplyUiLanguage();

        if (SpeechFollowsUi)
        {
            ApplySpeechLanguage();
        }

        Status = CurrentLanguageStatus();
        ScheduleSave();
        RaiseStateChanged();
    }

    /// <summary>
    /// Chooses the announcement language independently of the interface. Null
    /// follows the interface, which is the default.
    /// </summary>
    public void SetSpeechLanguage(string? languageTag)
    {
        var normalized = SettingsService.NormalizeLanguageSetting(languageTag);
        var stored = string.Equals(normalized, _text.Locale, StringComparison.OrdinalIgnoreCase)
            ? null
            : normalized;

        if (string.Equals(_settings.SpeechLanguage, stored, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.SpeechLanguage = stored;
        ApplySpeechLanguage();
        Status = CurrentLanguageStatus();
        ScheduleSave();
        RaiseStateChanged();
    }

    public void SetTheme(string themeId)
    {
        var theme = ThemeCatalog.Get(themeId);
        if (!string.Equals(theme.Id, ThemeId, StringComparison.OrdinalIgnoreCase))
        {
            ApplyTheme(theme, save: true);
        }
    }

    public void CycleTheme()
    {
        var themes = ThemeCatalog.All;
        var index = 0;
        for (var i = 0; i < themes.Count; i++)
        {
            if (string.Equals(themes[i].Id, ThemeId, StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        SetTheme(themes[(index + 1) % themes.Count].Id);
    }

    public void MarkCloseToTrayExplained()
    {
        if (_settings.CloseToTrayExplained)
        {
            return;
        }

        _settings.CloseToTrayExplained = true;
        SaveNow();
    }

    /// <summary>
    /// Reports that the settings file could not be read. The wording belongs to
    /// the view model rather than the loader: the loader runs before any catalog
    /// is available, and the language setting is usually the data that was lost,
    /// so the recovered defaults select the English catalog.
    /// </summary>
    public void ReportSettingsRecovery(string? backupFileName) =>
        ReportStatus(backupFileName is null
            ? _text[LocalizationKeys.StatusSettingsRecoveredNoBackup]
            : _text.Format(LocalizationKeys.StatusSettingsRecovered, backupFileName));

    public void ReportStatus(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        Status = string.IsNullOrWhiteSpace(Status) ? message : $"{message} {Status}";
    }

    public void SaveNow()
    {
        _saveTimer.Stop();
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = _text.Format(LocalizationKeys.StatusSaveFailed, ex.Message);
        }
    }

    public void Shutdown()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _announcementTimer.Stop();
        _uiTimer.Stop();
        _saveTimer.Stop();
        _breakReminderTimer.Stop();

        SystemEvents.TimeChanged -= OnSystemTimeChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.SessionSwitch -= OnSessionSwitch;

        _speech.Stop();
        _speech.Dispose();
        _speech.SpeechFailed -= OnSpeechFailed;

        SaveNow();
    }

    public void Dispose() => Shutdown();

    private void ApplyUiLanguage()
    {
        var oldReady = _text[LocalizationKeys.CaptionReady];
        var choice = LocaleResolver.ResolveUi(_settings.UiLanguage);

        _text = LocalizationCatalog.CreateUiText(choice.Locale, choice.RequestedLocale);
        CultureScope.Apply(_text.Culture);

        Strings = new UiStrings(_text);
        OnPropertyChanged(nameof(Strings));
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(FlowDirection));
        OnPropertyChanged(nameof(WpfLanguage));
        OnPropertyChanged(nameof(MuteTooltip));
        OnPropertyChanged(nameof(UiLanguageSetting));
        OnPropertyChanged(nameof(FollowsSystemLanguage));
        OnPropertyChanged(nameof(SystemLanguageName));

        ThemeDisplayName = _text[ThemeCatalog.Get(ThemeId).NameKey];
        OnPropertyChanged(nameof(VoiceCharacterName));

        if (string.Equals(_caption, oldReady, StringComparison.Ordinal))
        {
            Caption = _text[LocalizationKeys.CaptionReady];
        }

        UpdateLiveTexts();
    }

    private void ApplySpeechLanguage()
    {
        var choice = LocaleResolver.ResolveSpeech(_settings.SpeechLanguage, _text.Locale);

        _formatter = TimeFormatterFactory.Resolve(choice.Locale);
        _catalog = PhraseCatalog.Load(PhraseCatalog.DefaultDirectory, choice.Locale);
        _selector = new PhraseSelector(_catalog.Phrases);

        OnPropertyChanged(nameof(AnnouncementLocale));
        OnPropertyChanged(nameof(AnnouncementLanguageName));
        OnPropertyChanged(nameof(HasVoiceForLanguage));
        OnPropertyChanged(nameof(AutomaticVoice));
        OnPropertyChanged(nameof(EffectiveVoice));
        OnPropertyChanged(nameof(SpeechLanguageSetting));
        OnPropertyChanged(nameof(SpeechFollowsUi));
    }

    /// <summary>
    /// Marks the delivery custom when the manual rate, volume, pitch or emphasis
    /// no longer matches a preset, rather than leaving a stale checkmark.
    /// </summary>
    private void SyncVoiceCharacter()
    {
        var match = VoiceCharacters.Match(
            _settings.SpeechRate,
            _settings.SpeechVolume,
            _settings.SpeechPitch,
            VoiceCharacters.ParseEmphasis(_settings.SpeechEmphasis));

        var id = match?.Id ?? VoiceCharacters.CustomId;
        if (string.Equals(_settings.VoiceCharacter, id, StringComparison.Ordinal))
        {
            return;
        }

        _settings.VoiceCharacter = id;
        OnPropertyChanged(nameof(VoiceCharacterId));
        OnPropertyChanged(nameof(VoiceCharacterName));
        RaiseStateChanged();
    }

    private void NotifyDelivery()
    {
        OnPropertyChanged(nameof(SpeechRate));
        OnPropertyChanged(nameof(SpeechVolume));
        OnPropertyChanged(nameof(SpeechPitch));
        OnPropertyChanged(nameof(EmphasisIndex));
        OnPropertyChanged(nameof(VoiceCharacterId));
        OnPropertyChanged(nameof(VoiceCharacterName));
    }

    /// <summary>
    /// Language and speech notes shown in the status line: a missing UI
    /// translation, missing time grammar, no installed voice for the language,
    /// or an empty phrase catalog. Used at startup and after a language change.
    /// </summary>
    private List<string> BuildLanguageNotes()
    {
        var notes = new List<string>();

        if (_catalog.Diagnostics.Count > 0)
        {
            notes.Add(_catalog.Diagnostics[0]);
        }

        if (_text.UsedFallback)
        {
            notes.Add(_text.Format(LocalizationKeys.StatusUiFallback, _text.RequestedLocale));
        }

        if (_formatter.UsedFallback)
        {
            notes.Add(_text.Format(
                LocalizationKeys.StatusGrammarFallback,
                LocaleRegistry.GetDisplayName(_formatter.Locale)));
        }

        if (!_speech.IsAvailable)
        {
            notes.Add(_text[LocalizationKeys.StatusNoVoice]);
        }
        else if (_speech.Voices.Count == 0)
        {
            notes.Add(_text[LocalizationKeys.StatusNoVoicesInstalled]);
        }
        else if (!HasVoiceForLanguage)
        {
            notes.Add(_text.Format(
                LocalizationKeys.TrayNoVoiceForLanguage,
                AnnouncementLanguageName));
        }

        if (_catalog.Phrases.Count == 0)
        {
            notes.Add(_text[LocalizationKeys.StatusNoPhrases]);
        }

        return notes;
    }

    private string CurrentLanguageStatus()
    {
        var notes = BuildLanguageNotes();
        return notes.Count > 0 ? string.Join(" ", notes) : IntervalStatusText();
    }

    private string IntervalStatusText() => Interval == AnnouncementInterval.Minutes45
        ? _text[LocalizationKeys.StatusInterval45]
        : _text.Format(LocalizationKeys.StatusInterval, (int)Interval);

    /// <summary>
    /// An automatic voice is passed explicitly rather than left null, because a
    /// null name would keep whatever voice SAPI last used instead of resetting to
    /// the Windows default or following the announcement language.
    /// </summary>
    private SpeechOptions CurrentSpeechOptions
    {
        get
        {
            var rate = _settings.SpeechRate;
            var pitch = _settings.SpeechPitch;

            if (_settings.SpeechVariation)
            {
                // A small jitter, well inside the preset, so a repeated line is
                // never rendered identically while staying intelligible.
                rate += _random.Next(-1, 2);
                pitch += _random.Next(-1, 2);
            }

            return new SpeechOptions(
                Math.Clamp(rate, -10, 10),
                _settings.SpeechVolume,
                EffectiveVoice,
                Math.Clamp(pitch, -10, 10),
                VoiceCharacters.ParseEmphasis(_settings.SpeechEmphasis));
        }
    }

    private Dispatcher Dispatcher => Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

    private void ExecuteSelectInterval(object? parameter)
    {
        if (parameter is string text && int.TryParse(text, out var minutes) && AnnouncementIntervals.IsSupported(minutes))
        {
            SelectInterval(AnnouncementIntervals.FromMinutes(minutes));
        }
        else if (parameter is AnnouncementInterval interval)
        {
            SelectInterval(interval);
        }
    }

    private void ApplyTheme(ThemeDefinition theme, bool save)
    {
        ThemeManager.Apply(theme);
        _settings.Theme = theme.Id;

        ThemeId = theme.Id;
        ThemeDisplayName = _text[theme.NameKey];
        Sparkles = theme.Sparkles;
        Glow = theme.Glow;
        IsTransparentTheme = theme.IsTransparent;

        if (save)
        {
            ScheduleSave();
        }

        RaiseStateChanged();
    }

    private void NotifyIntervalProperties()
    {
        OnPropertyChanged(nameof(Interval));
        OnPropertyChanged(nameof(IsInterval15));
        OnPropertyChanged(nameof(IsInterval30));
        OnPropertyChanged(nameof(IsInterval45));
        OnPropertyChanged(nameof(IsInterval60));
    }

    private void OnAnnouncementTimerTick(object? sender, EventArgs e)
    {
        _announcementTimer.Stop();

        if (_schedule.TryConsumeDue(out var dueAt))
        {
            Announce(dueAt);
        }

        ArmAnnouncementTimer();
    }

    private void ArmAnnouncementTimer()
    {
        _announcementTimer.Stop();

        var next = _schedule.Next;
        if (next is null)
        {
            NextAnnouncementText = _text[LocalizationKeys.StatusNoAnnouncement];
            return;
        }

        var delay = next.Value - _clock.Now;
        if (delay < TimeSpan.FromMilliseconds(300))
        {
            delay = TimeSpan.FromMilliseconds(300);
        }

        // Re-check at least hourly so external clock changes are noticed even
        // if a system event is missed. This is a single-shot timer, not polling.
        if (delay > TimeSpan.FromMinutes(61))
        {
            delay = TimeSpan.FromMinutes(61);
        }

        _announcementTimer.Interval = delay;
        _announcementTimer.Start();
        NextAnnouncementText = BuildNextAnnouncementText(next.Value);
        RaiseStateChanged();
    }

    private void Announce(DateTimeOffset when)
    {
        if (_settings.Muted)
        {
            return;
        }

        if (IsQuietNow)
        {
            Status = _text[LocalizationKeys.StatusQuietHours];
            return;
        }

        var local = TimeZoneInfo.ConvertTime(when, TimeZoneInfo.Local).DateTime;
        var timeText = _formatter.Formatter.Format(local, new TimeFormatOptions(_settings.UseNaturalTime, _settings.Use24Hour));
        var joke = TrySelectJoke(local);
        var utterance = joke is null ? timeText : $"{timeText} {joke}";

        Caption = utterance;
        Status = _text.Format(LocalizationKeys.StatusSpokenAt, local.ToString("HH:mm", _text.Culture));
        _settings.LastSpokenAt = _clock.Now;
        ScheduleSave();

        PlayChime();
        _speech.Speak(utterance, CurrentSpeechOptions);
    }

    private void OnBreakReminderTimerTick(object? sender, EventArgs e)
    {
        _breakReminderTimer.Stop();

        if (_disposed || !_settings.BreakRemindersEnabled)
        {
            return;
        }

        if (_nextBreakReminderAt is { } due && _clock.Now >= due)
        {
            ShowBreakReminder();
            _nextBreakReminderAt = _clock.Now.AddMinutes(_settings.BreakReminderMinutes);
        }

        ArmBreakReminderTimer(reset: false);
    }

    /// <summary>
    /// A break reminder is scheduled speech, so mute and quiet hours silence it;
    /// the next one is still queued so it resumes after the window ends.
    /// </summary>
    private void ShowBreakReminder()
    {
        if (_settings.Muted || IsQuietNow)
        {
            return;
        }

        var local = _clock.Now.ToLocalTime().DateTime;
        var timeText = _formatter.Formatter.Format(
            local,
            new TimeFormatOptions(_settings.UseNaturalTime, _settings.Use24Hour));
        var phrase = TrySelectBreakPhrase(local);
        var utterance = phrase is null ? timeText : $"{timeText} {phrase}";

        Caption = utterance;
        Status = _text.Format(LocalizationKeys.StatusSpokenAt, local.ToString("HH:mm", _text.Culture));
        _settings.LastSpokenAt = _clock.Now;
        ScheduleSave();

        PlayChime();
        _speech.Speak(utterance, CurrentSpeechOptions);
    }

    private string? TrySelectBreakPhrase(DateTime localNow)
    {
        if (!ContentTones.TryParse(_settings.Tone, out var tone))
        {
            tone = ContentTone.Cheeky;
        }

        var sessionMinutes = (int)Math.Max(0, (_clock.Now - _startedAt).TotalMinutes);
        var request = new PhraseRequest(
            tone,
            _settings.FamilyFriendly,
            new HashSet<PhraseCategory> { PhraseCategory.Break },
            localNow,
            sessionMinutes);

        return _selector.Select(request)?.Text;
    }

    private void ArmBreakReminderTimer(bool reset)
    {
        _breakReminderTimer.Stop();

        if (!_started || _disposed || !_settings.BreakRemindersEnabled)
        {
            _nextBreakReminderAt = null;
            return;
        }

        if (reset || _nextBreakReminderAt is null)
        {
            _nextBreakReminderAt = _clock.Now.AddMinutes(_settings.BreakReminderMinutes);
        }

        var delay = _nextBreakReminderAt.Value - _clock.Now;
        if (delay < TimeSpan.FromMilliseconds(300))
        {
            delay = TimeSpan.FromMilliseconds(300);
        }

        // Like the announcement timer, re-check at least hourly so sleep and
        // clock changes are noticed without a long single-shot wait.
        if (delay > TimeSpan.FromMinutes(61))
        {
            delay = TimeSpan.FromMinutes(61);
        }

        _breakReminderTimer.Interval = delay;
        _breakReminderTimer.Start();
    }

    private string FormatClockMinutes(int minutes) =>
        (DateTime.Today.AddMinutes(minutes)).ToString(
            _settings.Use24Hour ? "HH:mm" : "h:mm tt",
            _text.Culture);

    private string? TrySelectJoke(DateTime localNow, bool alwaysInclude = false)
    {
        if (!alwaysInclude && !JokePolicy.IncludeJoke(_settings.JokePercent, _random.Next(100)))
        {
            return null;
        }

        if (!ContentTones.TryParse(_settings.Tone, out var tone))
        {
            tone = ContentTone.Cheeky;
        }

        var categories = PhraseGroups.Enabled(_settings.DisabledPhraseGroups);
        if ((categories.Contains(PhraseCategory.Rare) || categories.Contains(PhraseCategory.Seasonal))
            && !RarePhrasePolicy.Include(_random.Next(100)))
        {
            categories.Remove(PhraseCategory.Rare);
            categories.Remove(PhraseCategory.Seasonal);
        }

        var sessionMinutes = (int)Math.Max(0, (_clock.Now - _startedAt).TotalMinutes);
        var request = new PhraseRequest(
            tone,
            _settings.FamilyFriendly,
            categories,
            localNow,
            sessionMinutes);

        return _selector.Select(request)?.Text;
    }

    private bool IsGroupEnabled(string groupId) =>
        !_settings.DisabledPhraseGroups.Contains(groupId, StringComparer.OrdinalIgnoreCase);

    private void SetGroupEnabled(string groupId, bool enabled, string propertyName)
    {
        var contains = _settings.DisabledPhraseGroups.Contains(groupId, StringComparer.OrdinalIgnoreCase);
        if (enabled == !contains)
        {
            return;
        }

        if (enabled)
        {
            _settings.DisabledPhraseGroups.RemoveAll(
                id => string.Equals(id, groupId, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            _settings.DisabledPhraseGroups.Add(groupId);
        }

        OnPropertyChanged(propertyName);
        ScheduleSave();
    }

    private void PlayChime()
    {
        if (_settings.ChimeEnabled)
        {
            System.Media.SystemSounds.Asterisk.Play();
        }
    }

    private void UpdateLiveTexts()
    {
        DigitalTime = FormatDigital(DateTime.Now);

        var next = _schedule.Next;
        NextAnnouncementText = next is { } value
            ? BuildNextAnnouncementText(value)
            : _text[LocalizationKeys.StatusNoAnnouncement];
    }

    private string BuildNextAnnouncementText(DateTimeOffset next)
    {
        var local = next.ToLocalTime();
        var time = _settings.Use24Hour
            ? local.ToString("HH:mm", _text.Culture)
            : local.ToString("h:mm tt", _text.Culture);
        var minutes = (int)Math.Ceiling((next - _clock.Now).TotalMinutes);
        return minutes <= 0
            ? _text.Format(LocalizationKeys.NextNow, time)
            : _text.Format(LocalizationKeys.NextRelative, time, minutes);
    }

    private string FormatDigital(DateTime now) =>
        _settings.Use24Hour ? now.ToString("HH:mm:ss") : now.ToString("h:mm:ss tt");

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void OnSystemTimeChanged(object? sender, EventArgs e) =>
        Dispatch(RescheduleAfterSystemChange);

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            Dispatch(RescheduleAfterSystemChange);
        }
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.SessionLogon)
        {
            Dispatch(RescheduleAfterSystemChange);
        }
    }

    private void RescheduleAfterSystemChange()
    {
        if (_disposed)
        {
            return;
        }

        _schedule.Reschedule();
        ArmAnnouncementTimer();
        UpdateLiveTexts();
    }

    private void Dispatch(Action action)
    {
        var dispatcher = Dispatcher;
        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(action);
        }
    }

    private void OnSpeechFailed(object? sender, string message) =>
        Dispatch(() => Status = _text.Format(LocalizationKeys.StatusSpeechError, message));

    private void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
