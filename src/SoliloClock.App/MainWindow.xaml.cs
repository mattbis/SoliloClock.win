using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using SoliloClock.Services;
using SoliloClock.ViewModels;

namespace SoliloClock;

public partial class MainWindow : Window
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x534C;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;

    private bool _allowClose;
    private HwndSource? _source;
    private bool _hotkeyRegistered;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        IsVisibleChanged += (_, _) => (DataContext as MainViewModel)?.SetWindowVisible(IsVisible);
    }

    /// <summary>Raised by the title-bar gear so the app can open the same settings dialog as the tray.</summary>
    public event EventHandler? SettingsRequested;

    public void ShowFromTray()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Show();
        Activate();
        (DataContext as MainViewModel)?.SetWindowVisible(true);
    }

    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldViewModel)
        {
            oldViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (e.NewValue is MainViewModel newViewModel)
        {
            newViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        ApplyHotkey();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Caption))
        {
            AnimateCaption();
        }
        else if (e.PropertyName == nameof(MainViewModel.HotkeyEnabled))
        {
            ApplyHotkey();
        }
    }

    /// <summary>
    /// A short pop on the caption bubble when speech starts. Reduced motion keeps
    /// the text readable without movement or fades.
    /// </summary>
    private void AnimateCaption()
    {
        CaptionBubble.BeginAnimation(UIElement.OpacityProperty, null);
        CaptionScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, null);
        CaptionScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, null);
        CaptionSlide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, null);

        if ((DataContext as MainViewModel)?.ReducedMotion == true)
        {
            CaptionBubble.Opacity = 1;
            CaptionScale.ScaleX = 1;
            CaptionScale.ScaleY = 1;
            CaptionSlide.Y = 0;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        CaptionBubble.BeginAnimation(
            UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        CaptionScale.BeginAnimation(
            System.Windows.Media.ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        CaptionScale.BeginAnimation(
            System.Windows.Media.ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        CaptionSlide.BeginAnimation(
            System.Windows.Media.TranslateTransform.YProperty,
            new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _source = PresentationSource.FromVisual(this) as HwndSource;
        _source?.AddHook(WndProc);
        ApplyHotkey();
    }

    private void ApplyHotkey()
    {
        if (_source is null)
        {
            return;
        }

        var viewModel = DataContext as MainViewModel;
        var wanted = viewModel?.HotkeyEnabled == true;
        if (wanted == _hotkeyRegistered)
        {
            return;
        }

        if (wanted)
        {
            _hotkeyRegistered = RegisterHotKey(
                _source.Handle,
                HotkeyId,
                ModControl | ModAlt,
                (uint)KeyInterop.VirtualKeyFromKey(Key.S));

            if (!_hotkeyRegistered)
            {
                viewModel?.ReportStatus(viewModel.Text[LocalizationKeys.StatusHotkeyUnavailable]);
            }
        }
        else
        {
            UnregisterHotKey(_source.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            (DataContext as MainViewModel)?.SpeakNow();
            handled = true;
        }

        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_hotkeyRegistered && _source is not null)
        {
            UnregisterHotKey(_source.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        _source?.RemoveHook(WndProc);
        _source = null;
        base.OnClosed(e);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        (DataContext as MainViewModel)?.SetWindowVisible(false);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Settings_Click(object sender, RoutedEventArgs e) =>
        SettingsRequested?.Invoke(this, EventArgs.Empty);

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();

            var viewModel = DataContext as MainViewModel;
            viewModel?.SetWindowVisible(false);

            if (viewModel is { ShouldExplainClose: true })
            {
                viewModel.MarkCloseToTrayExplained();
                // The native dialog does not inherit the window's FlowDirection.
                var options = viewModel.Text.IsRightToLeft
                    ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
                    : MessageBoxOptions.None;

                MessageBox.Show(
                    viewModel.Text[LocalizationKeys.CloseToTrayMessage],
                    viewModel.Strings.AppName,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information,
                    MessageBoxResult.OK,
                    options);
            }

            return;
        }

        base.OnClosing(e);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        if (WindowState == WindowState.Minimized && IsVisible)
        {
            Hide();
            (DataContext as MainViewModel)?.SetWindowVisible(false);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState != System.Windows.Input.MouseButtonState.Pressed)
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
