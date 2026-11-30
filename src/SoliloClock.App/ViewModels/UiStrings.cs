using SoliloClock.Services;

namespace SoliloClock.ViewModels;

/// <summary>
/// Named, bindable view of the current <see cref="UiText"/>. XAML binds
/// <c>Strings.SpeakNow</c> rather than an indexer, so a renamed key is a compile
/// error instead of a silent blank.
/// </summary>
public sealed class UiStrings
{
    public UiStrings(UiText text)
    {
        AppName = text[LocalizationKeys.AppName];
        BrandTitle = text[LocalizationKeys.AppBrand];
        HideToTray = text[LocalizationKeys.WindowHideToTray];
        CloseToTray = text[LocalizationKeys.WindowCloseToTray];
        IntervalHeading = text[LocalizationKeys.IntervalHeading];
        Interval15Tooltip = text[LocalizationKeys.IntervalTooltip15];
        Interval30Tooltip = text[LocalizationKeys.IntervalTooltip30];
        Interval45Tooltip = text[LocalizationKeys.IntervalTooltip45];
        Interval60Tooltip = text[LocalizationKeys.IntervalTooltip60];
        SpeakNow = text[LocalizationKeys.ActionSpeakNow];
        FeelingLucky = text[LocalizationKeys.ActionFeelingLucky];
        ChangeTheme = text[LocalizationKeys.ActionChangeTheme];
        AlwaysOnTop = text[LocalizationKeys.ActionAlwaysOnTop];
        WindowOpacity = text[LocalizationKeys.OpacityLabel];
        FooterHint = text[LocalizationKeys.FooterHint];
        AnalogClockName = text[LocalizationKeys.A11yClock];
        LastSpokenName = text[LocalizationKeys.A11yLastSpoken];
        SpeakNowAutomation = text[LocalizationKeys.A11ySpeakNow];
        SettingsTitle = text[LocalizationKeys.SettingsTitle];
        TwentyFourHour = text[LocalizationKeys.SettingsTwentyFourHour];
        NaturalTime = text[LocalizationKeys.SettingsNaturalTime];
        JokeRate = text[LocalizationKeys.SettingsJokeRate];
        Tone = text[LocalizationKeys.SettingsTone];
        TonePolite = text[LocalizationKeys.SettingsTonePolite];
        ToneCheeky = text[LocalizationKeys.SettingsToneCheeky];
        ToneUnhinged = text[LocalizationKeys.SettingsToneUnhinged];
        FamilyFriendly = text[LocalizationKeys.SettingsFamilyFriendly];
        SpeechRate = text[LocalizationKeys.SettingsSpeechRate];
        SpeechVolume = text[LocalizationKeys.SettingsSpeechVolume];
        Content = text[LocalizationKeys.SettingsContent];
        CategoryComputer = text[LocalizationKeys.SettingsCategoryComputer];
        CategoryDaytime = text[LocalizationKeys.SettingsCategoryDaytime];
        CategoryBreak = text[LocalizationKeys.SettingsCategoryBreak];
        CategoryFortune = text[LocalizationKeys.SettingsCategoryFortune];
        CategoryRare = text[LocalizationKeys.SettingsCategoryRare];
        CategoryUser = text[LocalizationKeys.SettingsCategoryUser];
        ChimeEnabled = text[LocalizationKeys.SettingsChimeEnabled];
        HotkeyEnabled = text[LocalizationKeys.SettingsHotkeyEnabled];
        QuietHours = text[LocalizationKeys.SettingsQuietHours];
        QuietHoursEnabled = text[LocalizationKeys.SettingsQuietHoursEnabled];
        QuietFrom = text[LocalizationKeys.SettingsQuietFrom];
        QuietUntil = text[LocalizationKeys.SettingsQuietUntil];
        BreakReminders = text[LocalizationKeys.SettingsBreakReminders];
        BreakRemindersEnabled = text[LocalizationKeys.SettingsBreakRemindersEnabled];
        SettingsClose = text[LocalizationKeys.SettingsClose];
        TestVoice = text[LocalizationKeys.TrayTestVoice];
        VoiceCharacter = text[LocalizationKeys.VoiceCharacter];
        CharacterNormal = text[LocalizationKeys.VoiceCharacterNormal];
        CharacterBrisk = text[LocalizationKeys.VoiceCharacterBrisk];
        CharacterSlow = text[LocalizationKeys.VoiceCharacterSlow];
        CharacterVerySlow = text[LocalizationKeys.VoiceCharacterVerySlow];
        CharacterGlacialRobot = text[LocalizationKeys.VoiceCharacterGlacialRobot];
        CharacterExcitedAnnouncer = text[LocalizationKeys.VoiceCharacterExcitedAnnouncer];
        CharacterSleepy = text[LocalizationKeys.VoiceCharacterSleepy];
    }

    public string AppName { get; }

    public string BrandTitle { get; }

    public string HideToTray { get; }

    public string CloseToTray { get; }

    public string IntervalHeading { get; }

    public string Interval15Tooltip { get; }

    public string Interval30Tooltip { get; }

    public string Interval45Tooltip { get; }

    public string Interval60Tooltip { get; }

    public string SpeakNow { get; }

    public string FeelingLucky { get; }

    public string ChangeTheme { get; }

    public string AlwaysOnTop { get; }

    public string WindowOpacity { get; }

    public string FooterHint { get; }

    public string AnalogClockName { get; }

    public string LastSpokenName { get; }

    public string SpeakNowAutomation { get; }

    public string SettingsTitle { get; }

    public string TwentyFourHour { get; }

    public string NaturalTime { get; }

    public string JokeRate { get; }

    public string Tone { get; }

    public string TonePolite { get; }

    public string ToneCheeky { get; }

    public string ToneUnhinged { get; }

    public string FamilyFriendly { get; }

    public string SpeechRate { get; }

    public string SpeechVolume { get; }

    public string Content { get; }

    public string CategoryComputer { get; }

    public string CategoryDaytime { get; }

    public string CategoryBreak { get; }

    public string CategoryFortune { get; }

    public string CategoryRare { get; }

    public string CategoryUser { get; }

    public string ChimeEnabled { get; }

    public string HotkeyEnabled { get; }

    public string QuietHours { get; }

    public string QuietHoursEnabled { get; }

    public string QuietFrom { get; }

    public string QuietUntil { get; }

    public string BreakReminders { get; }

    public string BreakRemindersEnabled { get; }

    public string SettingsClose { get; }

    public string TestVoice { get; }

    public string VoiceCharacter { get; }

    public string CharacterNormal { get; }

    public string CharacterBrisk { get; }

    public string CharacterSlow { get; }

    public string CharacterVerySlow { get; }

    public string CharacterGlacialRobot { get; }

    public string CharacterExcitedAnnouncer { get; }

    public string CharacterSleepy { get; }
}
