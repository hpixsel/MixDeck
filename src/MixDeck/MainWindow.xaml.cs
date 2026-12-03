using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MixDeck.ViewModels;

namespace MixDeck;

public partial class MainWindow : Window
{
    readonly App _app;
    Point _dragStart;
    AppViewModel? _dragCandidate;
    /// <summary>The "…" button whose menu opened a dialog; it gets focus back when the dialog closes.</summary>
    UIElement? _returnFocus;

    MainViewModel Vm => (MainViewModel)DataContext;

    public MainWindow(App app)
    {
        _app = app;
        InitializeComponent();
        Icon = AppIcon.CreateImage(64);
        Logo.Source = AppIcon.CreateImage(64);
        // High Contrast keeps the system title bar
        SourceInitialized += (_, _) => { if (!SystemParameters.HighContrast) TintTitleBar(); };
        FxLayer.Closed += ReturnFocus;
        // A screen reader "pressed" an app chip (an event attribute inside the chip template breaks WPF's connection ids)
        AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(Chip_Click));
        SettingsLayer.IsVisibleChanged += (_, _) => { if (!SettingsLayer.IsVisible) ReturnFocus(); };
    }

    void ReturnFocus()
    {
        if (!IsVisible) return;
        (_returnFocus ?? SettingsToggle).Focus();
        _returnFocus = null;
    }

    /// <summary>Windows 11: paint the title bar in the window background colour so the chrome blends in.</summary>
    void TintTitleBar()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int dark = 1, caption = 0x0014100E /* #0E1014 as COLORREF */, text = 0x00F0EAE8;
        DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref dark, sizeof(int));
        DwmSetWindowAttribute(hwnd, 35 /* DWMWA_CAPTION_COLOR */, ref caption, sizeof(int));
        DwmSetWindowAttribute(hwnd, 36 /* DWMWA_TEXT_COLOR */, ref text, sizeof(int));
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    protected override void OnClosing(CancelEventArgs e)
    {
        // The close button hides to the tray; audio keeps running. Exit from the tray menu.
        if (!_app.IsExiting)
        {
            e.Cancel = true;
            RememberBounds();
            Hide();
        }
        base.OnClosing(e);
    }

    /// <summary>Puts the window where it was last time, if that spot is still on a screen.</summary>
    public void PlaceFromConfig(Model.AppConfig cfg)
    {
        if (cfg.WindowBounds is not [var left, var top, var width, var height]) return;
        // Keep the title bar reachable: at least 100×40 DIPs of it must land on the virtual desktop
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                              SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var title = new Rect(left, top, width, 40);
        title.Intersect(screen);
        if (title.IsEmpty || title.Width < 100 || title.Height < 40) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = left;
        Top = top;
        Width = Math.Max(MinWidth, width);
        Height = Math.Max(MinHeight, height);
        if (cfg.WindowMaximized) WindowState = WindowState.Maximized;
    }

    /// <summary>Stores the window's normal (un-maximised) bounds in the config.</summary>
    public void RememberBounds()
    {
        if (DataContext is not MainViewModel vm || !IsLoaded) return;
        var b = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
        if (b.IsEmpty) return;
        vm.Service.Config.WindowBounds = [b.Left, b.Top, b.Width, b.Height];
        vm.Service.Config.WindowMaximized = WindowState == WindowState.Maximized;
        vm.Service.Save();
    }

    #region Drag & drop of app chips between channels

    void Chip_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(this);
        _dragCandidate = (sender as FrameworkElement)?.DataContext as AppViewModel;
    }

    void Chip_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragCandidate == null) return;
        var d = e.GetPosition(this) - _dragStart;
        if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        var app = _dragCandidate;
        _dragCandidate = null;
        DragDrop.DoDragDrop((DependencyObject)sender, new DataObject(typeof(AppViewModel), app), DragDropEffects.Move);
        foreach (var ch in Vm.Channels) ch.IsDropTarget = false;
    }

    void Chip_MouseUp(object sender, MouseButtonEventArgs e)
    {
        // Released without dragging: it was a click, so show this app's own volume
        if (_dragCandidate == null || (sender as FrameworkElement)?.DataContext is not AppViewModel app) return;
        _dragCandidate = null;
        OpenAppVolume((FrameworkElement)sender, app, keyboard: false);
        e.Handled = true;
    }

    void Chip_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Space) || (sender as FrameworkElement)?.DataContext is not AppViewModel app) return;
        OpenAppVolume((FrameworkElement)sender, app, keyboard: true);
        e.Handled = true;
    }

    /// <summary>A screen reader "pressed" the chip (see Controls.Chip).</summary>
    void Chip_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Controls.Chip { DataContext: AppViewModel app } chip) return;
        OpenAppVolume(chip, app, keyboard: true);
        e.Handled = true;
    }

    void OpenAppVolume(FrameworkElement chip, AppViewModel app, bool keyboard)
    {
        AppVolumePopup.DataContext = app;
        AppVolumePopup.PlacementTarget = chip;
        AppVolumePopup.IsOpen = true;
        if (keyboard) Dispatcher.BeginInvoke(AppVolumeSlider.FocusKnob, System.Windows.Threading.DispatcherPriority.Input);
    }

    void AppVolumePopup_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        AppVolumePopup.IsOpen = false;
        (AppVolumePopup.PlacementTarget as UIElement)?.Focus();
        e.Handled = true;
    }

    void Profile_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 1 && e.AddedItems[0] is ProfileViewModel p && p != Vm.ActiveProfile)
            Vm.ApplyProfile(p, automatic: false);
    }

    static ChannelViewModel? DropTarget(object sender, DragEventArgs e)
    {
        var ch = (sender as FrameworkElement)?.DataContext as ChannelViewModel;
        var app = e.Data.GetData(typeof(AppViewModel)) as AppViewModel;
        return ch != null && app != null && ch.IsAppChannel && app.ChannelId != ch.Id ? ch : null;
    }

    void Channel_DragOver(object sender, DragEventArgs e)
    {
        var ch = DropTarget(sender, e);
        e.Effects = ch != null ? DragDropEffects.Move : DragDropEffects.None;
        if (ch != null) ch.IsDropTarget = true;
        e.Handled = true;
    }

    void Channel_DragLeave(object sender, DragEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ChannelViewModel ch) ch.IsDropTarget = false;
    }

    void Channel_Drop(object sender, DragEventArgs e)
    {
        var ch = DropTarget(sender, e);
        if (ch != null && e.Data.GetData(typeof(AppViewModel)) is AppViewModel app) Vm.MoveApp(app, ch);
        foreach (var c in Vm.Channels) c.IsDropTarget = false;
        e.Handled = true;
    }

    #endregion

    #region Menus

    /// <summary>Right-click on a chip: "Move to" each other app channel.</summary>
    void Chip_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var chip = (FrameworkElement)sender;
        if (chip.DataContext is not AppViewModel app || chip.ContextMenu == null) return;
        var menu = chip.ContextMenu;
        menu.Items.Clear();
        menu.Items.Add(new MenuItem { Header = app.DisplayName, IsEnabled = false });
        menu.Items.Add(new Separator());
        foreach (var ch in Vm.Channels.Where(c => c.IsAppChannel))
        {
            var item = new MenuItem
            {
                Header = $"Move to: {ch.Name}",
                IsEnabled = ch.Id != app.ChannelId,
                Icon = new TextBlock { Text = ch.Glyph, FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"), Foreground = ch.Accent },
            };
            item.Click += (_, _) => Vm.MoveApp(app, ch);
            menu.Items.Add(item);
        }
    }

    /// <summary>Output menu: fallback devices (checkable, used in order) and delete.</summary>
    void MixMenu_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.DataContext is not MixViewModel mix) return;
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        menu.Items.Add(new MenuItem { Header = "Fallback devices (used when the main one is unplugged)", IsEnabled = false });
        var fallbacks = mix.Fallbacks;
        // Unplugged fallbacks stay listed so they can still be unticked
        var missing = fallbacks.Where(id => Vm.OutputDevices.All(d => d.Id != id)).Select(id => new DeviceOption(id, "Fallback device (not connected)"));
        foreach (var dev in Vm.OutputDevices.Concat(missing).Where(d => d.Id != null && d.Id != mix.OutputDeviceId))
        {
            int order = fallbacks.ToList().IndexOf(dev.Id!);
            var item = new MenuItem
            {
                Header = order >= 0 ? $"{order + 1}. {dev.Name}" : dev.Name,
                IsCheckable = true,
                IsChecked = order >= 0,
                StaysOpenOnClick = false,
            };
            item.Click += (_, _) => mix.ToggleFallback(dev.Id!);
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var fx = new MenuItem { Header = "EQ and limiter…" };
        fx.Click += (_, _) => { _returnFocus = button; Vm.OpenOutputFx(mix); };
        menu.Items.Add(fx);
        var delete = new MenuItem { Header = "Remove output…", IsEnabled = Vm.Mixes.Count > 1 };
        delete.Click += (_, _) =>
        {
            if (Confirm($"Remove the output “{mix.Name}”?", "Every channel's volume on it, its EQ and its fallback devices are deleted.", "Remove output"))
                mix.DeleteCommand.Execute(null);
        };
        menu.Items.Add(delete);
        menu.IsOpen = true;
    }

    void ChannelMenu_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.DataContext is not ChannelViewModel ch) return;
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        if (ch.IsInput)
        {
            var fx = new MenuItem { Header = "Microphone effects…" };
            fx.Click += (_, _) => { _returnFocus = button; Vm.OpenInputFx(ch); };
            menu.Items.Add(fx);
        }
        var duck = new MenuItem { Header = "Auto-ducking…" };
        duck.Click += (_, _) => { _returnFocus = button; Vm.OpenSettings("ducking"); };
        menu.Items.Add(duck);
        if (ch.CanDelete)
        {
            menu.Items.Add(new Separator());
            var delete = new MenuItem { Header = "Remove channel…" };
            delete.Click += (_, _) =>
            {
                string detail = ch.IsInput
                    ? "Its volumes on every output and its microphone effects are deleted."
                    : "Its apps go back to System, and its volumes on every output are deleted.";
                if (Confirm($"Remove the channel “{ch.Name}”?", detail, "Remove channel")) ch.DeleteCommand.Execute(null);
            };
            menu.Items.Add(delete);
        }
        menu.IsOpen = true;
    }

    void MoreButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.ContextMenu == null) return;
        button.ContextMenu.DataContext = button.DataContext;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.Placement = PlacementMode.Bottom;
        button.ContextMenu.IsOpen = true;
    }

    void AddChannelButton_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = AddChannelButton, Placement = PlacementMode.Bottom };
        var apps = new MenuItem { Header = "App channel" };
        foreach (var (icon, label) in new[] { ("app", "General"), ("browser", "Browser"), ("music", "Music"), ("chat", "Chat"), ("game", "Games") })
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => Vm.AddAppChannel(icon);
            apps.Items.Add(item);
        }
        menu.Items.Add(apps);

        var inputs = new MenuItem { Header = "Microphone or other input" };
        foreach (var dev in Vm.InputDevices)
        {
            var item = new MenuItem { Header = dev.Name };
            item.Click += (_, _) => Vm.AddInputChannel(dev);
            inputs.Items.Add(item);
        }
        if (inputs.Items.Count == 0) inputs.Items.Add(new MenuItem { Header = "No recording devices", IsEnabled = false });
        menu.Items.Add(inputs);
        menu.IsOpen = true;
    }

    #endregion

    void UpdateBadge_Click(object sender, RoutedEventArgs e) => Vm.OpenSettings("updates");

    /// <summary>Asks before something that can't be undone; the question names what goes.</summary>
    public static bool Confirm(string question, string detail, string action) => Views.ConfirmDialog.Ask(question, detail, action);

    void InlineEdit_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
        {
            // Moving focus away commits the binding (UpdateSourceTrigger=LostFocus)
            Keyboard.ClearFocus();
            FocusManager.SetFocusedElement(this, this);
        }
    }
}
