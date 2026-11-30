using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SoliloClock.ViewModels;

namespace SoliloClock;

public partial class SettingsWindow : Window
{
    private bool _syncing;

    public SettingsWindow()
    {
        InitializeComponent();
        Height = Math.Min(780, SystemParameters.WorkArea.Height - 40);
        Loaded += (_, _) => SyncFromViewModel();
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private void SyncFromViewModel()
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        _syncing = true;
        try
        {
            Joke0.IsChecked = viewModel.JokePercent == 0;
            Joke10.IsChecked = viewModel.JokePercent == 10;
            Joke25.IsChecked = viewModel.JokePercent == 25;
            Joke50.IsChecked = viewModel.JokePercent == 50;
            Joke100.IsChecked = viewModel.JokePercent == 100;

            TonePolite.IsChecked = viewModel.ToneIndex == 0;
            ToneCheeky.IsChecked = viewModel.ToneIndex == 1;
            ToneUnhinged.IsChecked = viewModel.ToneIndex == 2;

            foreach (var button in CharacterButtons())
            {
                button.IsChecked = string.Equals(
                    button.Tag as string,
                    viewModel.VoiceCharacterId,
                    StringComparison.OrdinalIgnoreCase);
            }

            Break30.IsChecked = viewModel.BreakReminderMinutes == 30;
            Break60.IsChecked = viewModel.BreakReminderMinutes == 60;
            Break90.IsChecked = viewModel.BreakReminderMinutes == 90;
            Break120.IsChecked = viewModel.BreakReminderMinutes == 120;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void JokeRate_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing || ViewModel is not { } viewModel)
        {
            return;
        }

        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, out var rate))
        {
            viewModel.JokePercent = rate;
        }
    }

    private void Tone_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing || ViewModel is not { } viewModel)
        {
            return;
        }

        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, out var index))
        {
            viewModel.ToneIndex = index;
        }
    }

    private void BreakInterval_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing || ViewModel is not { } viewModel)
        {
            return;
        }

        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, out var minutes))
        {
            viewModel.BreakReminderMinutes = minutes;
        }
    }

    private void VoiceCharacter_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing || ViewModel is not { } viewModel)
        {
            return;
        }

        if (sender is RadioButton { Tag: string id } && !string.IsNullOrWhiteSpace(id))
        {
            viewModel.SetVoiceCharacter(id);
        }
    }

    private RadioButton[] CharacterButtons() => new[]
    {
        CharacterNormal,
        CharacterBrisk,
        CharacterSlow,
        CharacterVerySlow,
        CharacterGlacialRobot,
        CharacterExcitedAnnouncer,
        CharacterSleepy,
    };

    private void TestVoice_Click(object sender, RoutedEventArgs e) => ViewModel?.TestVoice();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove can race window activation; nothing to recover.
        }
    }
}
