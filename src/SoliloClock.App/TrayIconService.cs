using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SoliloClock.Models;
using SoliloClock.Services;
using SoliloClock.ViewModels;

namespace SoliloClock;

/// <summary>
/// System-tray presence. Owned by the UI thread; the menu is rebuilt whenever
/// the view model reports a state change so checkmarks and labels stay true.
/// Labels come from the active UI language, never from hardcoded literals.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private const int MaxTooltipLength = 63;

    private readonly MainViewModel _viewModel;
    private readonly MainWindow _window;
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _icon;
    private bool _disposed;

    /// <summary>Raised when the tray asks for the settings window.</summary>
    public event EventHandler? SettingsRequested;

    public TrayIconService(MainViewModel viewModel, MainWindow window)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _window = window ?? throw new ArgumentNullException(nameof(window));

        _icon = AppIconFactory.Create();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = TextTruncation.Truncate(_viewModel.Strings.AppName, MaxTooltipLength),
            Visible = true,
        };

        _notifyIcon.MouseClick += OnMouseClick;
        _viewModel.StateChanged += OnViewModelStateChanged;

        RebuildMenu();
    }

    public void ShowBalloon(string title, string message)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _notifyIcon.ShowBalloonTip(5000, Truncate(title, 60), Truncate(message, 250), ToolTipIcon.Info);
        }
        catch (Exception)
        {
            // Balloon tips are best-effort; the status line carries the message too.
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _viewModel.StateChanged -= OnViewModelStateChanged;
        _notifyIcon.MouseClick -= OnMouseClick;
        _notifyIcon.Visible = false;

        var menu = _notifyIcon.ContextMenuStrip;
        _notifyIcon.ContextMenuStrip = null;
        menu?.Dispose();
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    private void OnViewModelStateChanged(object? sender, EventArgs e) => RebuildMenu();

    private void OnMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ShowClock();
        }
    }

    private void ShowClock()
    {
        if (_disposed)
        {
            return;
        }

        _window.ShowFromTray();
    }

    private void RebuildMenu()
    {
        if (_disposed)
        {
            return;
        }

        var text = _viewModel.Text;
        // A WinForms menu is not a WPF visual, so the window's FlowDirection never
        // reaches it. Mirror it explicitly for right-to-left languages.
        var menu = new ContextMenuStrip
        {
            RightToLeft = text.IsRightToLeft ? RightToLeft.Yes : RightToLeft.No,
        };

        var speak = new ToolStripMenuItem(text[LocalizationKeys.TraySpeakNow]);
        speak.Click += (_, _) => _viewModel.SpeakNow();
        menu.Items.Add(speak);

        menu.Items.Add(new ToolStripSeparator());

        foreach (var interval in AnnouncementIntervals.All)
        {
            var item = new ToolStripMenuItem(text[IntervalKey(interval)])
            {
                Checked = _viewModel.Interval == interval,
            };
            item.Click += (_, _) => _viewModel.SelectInterval(interval);
            menu.Items.Add(item);
        }

        menu.Items.Add(new ToolStripSeparator());

        var mute = new ToolStripMenuItem(_viewModel.IsMuted
            ? text[LocalizationKeys.TrayUnmute]
            : text[LocalizationKeys.TrayMute])
        {
            Checked = _viewModel.IsMuted,
        };
        mute.Click += (_, _) => _viewModel.IsMuted = !_viewModel.IsMuted;
        menu.Items.Add(mute);

        var themes = new ToolStripMenuItem(text[LocalizationKeys.TrayTheme]);
        foreach (var theme in ThemeCatalog.All)
        {
            var item = new ToolStripMenuItem(text[theme.NameKey])
            {
                Checked = string.Equals(theme.Id, _viewModel.ThemeId, StringComparison.OrdinalIgnoreCase),
                ToolTipText = text[theme.DescriptionKey],
            };
            item.Click += (_, _) => _viewModel.SetTheme(theme.Id);
            themes.DropDownItems.Add(item);
        }

        menu.Items.Add(themes);

        var options = new ToolStripMenuItem(text[LocalizationKeys.TrayOptions]);
        options.DropDownItems.Add(BuildLanguageMenu(text));
        options.DropDownItems.Add(BuildAnnounceInMenu(text));
        options.DropDownItems.Add(BuildVoiceMenu(text));
        options.DropDownItems.Add(BuildVoiceCharacterMenu(text));

        var reducedMotion = new ToolStripMenuItem(text[LocalizationKeys.TrayReducedMotion])
        {
            Checked = _viewModel.ReducedMotionSetting,
        };
        reducedMotion.Click += (_, _) => _viewModel.ReducedMotionSetting = !_viewModel.ReducedMotionSetting;
        options.DropDownItems.Add(reducedMotion);

        var alwaysOnTop = new ToolStripMenuItem(text[LocalizationKeys.TrayAlwaysOnTop])
        {
            Checked = _viewModel.AlwaysOnTop,
        };
        alwaysOnTop.Click += (_, _) => _viewModel.AlwaysOnTop = !_viewModel.AlwaysOnTop;
        options.DropDownItems.Add(alwaysOnTop);

        options.DropDownItems.Add(new ToolStripSeparator());

        var settings = new ToolStripMenuItem(text[LocalizationKeys.TraySettings]);
        settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        options.DropDownItems.Add(settings);

        menu.Items.Add(options);

        menu.Items.Add(new ToolStripSeparator());

        var next = new ToolStripMenuItem(_viewModel.NextAnnouncementText)
        {
            Enabled = false,
        };
        menu.Items.Add(next);

        var show = new ToolStripMenuItem(text[LocalizationKeys.TrayShow]);
        show.Click += (_, _) => ShowClock();
        menu.Items.Add(show);

        var exit = new ToolStripMenuItem(text[LocalizationKeys.TrayExit]);
        exit.Click += (_, _) =>
        {
            if (System.Windows.Application.Current is App app)
            {
                app.ExitApplication();
            }
        };
        menu.Items.Add(exit);

        var previous = _notifyIcon.ContextMenuStrip;
        _notifyIcon.ContextMenuStrip = menu;
        previous?.Dispose();

        _notifyIcon.Text = TextTruncation.Truncate(_viewModel.ShortStatus, MaxTooltipLength);
    }

    /// <summary>
    /// Interface language: automatic (the Windows display language) by default,
    /// with every shipped catalog as an explicit override.
    /// </summary>
    private ToolStripMenuItem BuildLanguageMenu(UiText text)
    {
        var language = new ToolStripMenuItem(text[LocalizationKeys.TrayLanguage]);

        var automatic = new ToolStripMenuItem(
            text.Format(LocalizationKeys.TrayLanguageAutomatic, _viewModel.SystemLanguageName))
        {
            Checked = _viewModel.FollowsSystemLanguage,
        };
        automatic.Click += (_, _) => _viewModel.SetUiLanguage(null);
        language.DropDownItems.Add(automatic);
        language.DropDownItems.Add(new ToolStripSeparator());

        foreach (var locale in _viewModel.ShippedLocales)
        {
            var item = new ToolStripMenuItem(LocaleLabel(locale, text))
            {
                Checked = !_viewModel.FollowsSystemLanguage
                    && string.Equals(locale.Tag, _viewModel.Text.Locale, StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (_, _) => _viewModel.SetUiLanguage(locale.Tag);
            language.DropDownItems.Add(item);
        }

        return language;
    }

    /// <summary>
    /// Announcement language, independent of the interface, so a French voice
    /// can speak while the window stays in English (or the reverse).
    /// </summary>
    private ToolStripMenuItem BuildAnnounceInMenu(UiText text)
    {
        var announce = new ToolStripMenuItem(text[LocalizationKeys.TrayAnnounceIn]);

        var sameAsUi = new ToolStripMenuItem(text[LocalizationKeys.TraySpeechSameAsUi])
        {
            Checked = _viewModel.SpeechFollowsUi,
        };
        sameAsUi.Click += (_, _) => _viewModel.SetSpeechLanguage(null);
        announce.DropDownItems.Add(sameAsUi);
        announce.DropDownItems.Add(new ToolStripSeparator());

        foreach (var locale in _viewModel.ShippedLocales)
        {
            var item = new ToolStripMenuItem(LocaleLabel(locale, text))
            {
                Checked = !_viewModel.SpeechFollowsUi
                    && string.Equals(
                        locale.Tag,
                        _viewModel.AnnouncementLocale,
                        StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (_, _) => _viewModel.SetSpeechLanguage(locale.Tag);
            announce.DropDownItems.Add(item);
        }

        return announce;
    }

    /// <summary>
    /// Lists only voices Windows actually reports, with the culture each one
    /// speaks, plus Test voice. Voices that speak the announcement language are
    /// grouped first, and a pinned voice that cannot speak it is labelled rather
    /// than left looking valid.
    /// </summary>
    private ToolStripMenuItem BuildVoiceMenu(UiText text)
    {
        var voice = new ToolStripMenuItem(text[LocalizationKeys.TrayVoice]);
        var voices = _viewModel.Voices;
        var language = _viewModel.AnnouncementLanguageName;

        var automatic = new ToolStripMenuItem(text.Format(
            LocalizationKeys.TrayVoiceAutomatic,
            language))
        {
            Checked = _viewModel.SelectedVoice is null,
        };

        if (_viewModel.AutomaticVoice is { } autoVoice)
        {
            automatic.ToolTipText = autoVoice;
        }

        automatic.Click += (_, _) => _viewModel.SetVoice(null);
        voice.DropDownItems.Add(automatic);

        if (voices.Count > 0)
        {
            voice.DropDownItems.Add(new ToolStripSeparator());

            var matching = voices
                .Where(installed => VoiceCatalog.Speaks(installed, _viewModel.AnnouncementLocale))
                .ToList();
            var others = voices
                .Where(installed => !VoiceCatalog.Speaks(installed, _viewModel.AnnouncementLocale))
                .ToList();

            if (matching.Count > 0)
            {
                voice.DropDownItems.Add(Header(text.Format(LocalizationKeys.TrayVoiceGroupMatching, language)));
                AddVoiceItems(voice, matching, text, language);
            }

            if (others.Count > 0)
            {
                if (matching.Count > 0)
                {
                    voice.DropDownItems.Add(new ToolStripSeparator());
                }

                voice.DropDownItems.Add(Header(text[LocalizationKeys.TrayVoiceGroupOther]));
                AddVoiceItems(voice, others, text, language);
            }

            voice.DropDownItems.Add(new ToolStripSeparator());

            var test = new ToolStripMenuItem(text[LocalizationKeys.TrayTestVoice]);
            test.Click += (_, _) => _viewModel.TestVoice();
            voice.DropDownItems.Add(test);
        }

        if (!_viewModel.HasVoiceForLanguage)
        {
            voice.DropDownItems.Add(new ToolStripSeparator());
            voice.DropDownItems.Add(Header(
                text.Format(LocalizationKeys.TrayNoVoiceForLanguage, language)));
        }

        return voice;
    }

    /// <summary>
    /// Delivery presets: the installed voice decides who speaks, these decide
    /// how. Test voice speaks with whichever preset is checked.
    /// </summary>
    private ToolStripMenuItem BuildVoiceCharacterMenu(UiText text)
    {
        var character = new ToolStripMenuItem(text[LocalizationKeys.VoiceCharacter]);

        foreach (var preset in VoiceCharacters.All)
        {
            var item = new ToolStripMenuItem(text[preset.NameKey])
            {
                Checked = string.Equals(
                    preset.Id,
                    _viewModel.VoiceCharacterId,
                    StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (_, _) => _viewModel.SetVoiceCharacter(preset.Id);
            character.DropDownItems.Add(item);
        }

        character.DropDownItems.Add(new ToolStripSeparator());

        var test = new ToolStripMenuItem(text[LocalizationKeys.TrayTestVoice]);
        test.Click += (_, _) => _viewModel.TestVoice();
        character.DropDownItems.Add(test);

        return character;
    }

    private void AddVoiceItems(
        ToolStripMenuItem menu,
        IEnumerable<VoiceOption> voices,
        UiText text,
        string language)
    {
        foreach (var installed in voices)
        {
            var label = string.IsNullOrWhiteSpace(installed.Culture)
                ? installed.Name
                : $"{installed.Name} ({installed.Culture})";

            var selected = string.Equals(
                installed.Name,
                _viewModel.SelectedVoice,
                StringComparison.OrdinalIgnoreCase);

            if (selected && !VoiceCatalog.Speaks(installed, _viewModel.AnnouncementLocale))
            {
                label += " — " + text.Format(LocalizationKeys.TrayVoiceIncompatible, language);
            }

            var item = new ToolStripMenuItem(label) { Checked = selected };
            item.Click += (_, _) => _viewModel.SetVoice(installed.Name);
            menu.DropDownItems.Add(item);
        }
    }

    private static ToolStripMenuItem Header(string label) => new(label)
    {
        Enabled = false,
    };

    /// <summary>
    /// A language's name, plus a draft marker while the locale is provisional, so
    /// choosing Welsh is an informed choice rather than a claim the app cannot keep.
    /// </summary>
    private static string LocaleLabel(LocaleDefinition locale, UiText text)
    {
        var name = LocaleRegistry.GetDisplayName(locale.Tag);
        return locale.IsProvisional
            ? name + text[LocalizationKeys.TrayProvisionalSuffix]
            : name;
    }

    private static string IntervalKey(AnnouncementInterval interval) => (int)interval switch
    {
        15 => LocalizationKeys.IntervalTooltip15,
        30 => LocalizationKeys.IntervalTooltip30,
        45 => LocalizationKeys.IntervalTooltip45,
        _ => LocalizationKeys.IntervalTooltip60,
    };

    private static string Truncate(string text, int maxLength) =>
        TextTruncation.Truncate(text, maxLength);
}
