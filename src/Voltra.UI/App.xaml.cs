using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Resources;
using Voltra.Core;
using Forms = System.Windows.Forms;

namespace Voltra.UI;

public partial class App : System.Windows.Application
{
    private const string MutexName = @"Local\Voltra_SingleInstance_v020";
    private const string ActivateEventName = @"Local\Voltra_ActivateWindow_v020";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _activateEvent;
    private Forms.NotifyIcon? _trayIcon;
    private Icon? _idleIcon;
    private Icon? _activeIcon;
    private MainWindow? _mainWindow;

    public VoltraSettings Settings { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        SessionEnding += (_, _) => SessionRunner.EndSession("windows_session_ending"); base.OnStartup(e);

        _instanceMutex = new Mutex(true, MutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            SignalExistingInstance();
            Shutdown(0);
            return;
        }

        StoragePaths.EnsureAppDataReady();
        Settings = JsonStore.ReadOrDefault(StoragePaths.ConfigFile, static () => new VoltraSettings());
        if (ApplyPortableUserDataFolders(Settings))
            JsonStore.WriteAtomic(StoragePaths.ConfigFile, Settings);
        ApplyLanguageDictionary(Settings.Language);

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        ThreadPool.RegisterWaitForSingleObject(
            _activateEvent,
            (_, _) => Dispatcher.BeginInvoke(RestoreMainWindow),
            null,
            Timeout.Infinite,
            false);

        SetupTrayIcon();

        _mainWindow = new MainWindow(this);
        MainWindow = _mainWindow;

        bool startMinimized = e.Args.Any(static a =>
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));

        if (!startMinimized)
            _mainWindow.Show();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        JsonStore.WriteAtomic(StoragePaths.ConfigFile, Settings);
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        _idleIcon?.Dispose();
        _activeIcon?.Dispose();
        _activateEvent?.Dispose();

        if (_instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch
            {
            }
            _instanceMutex.Dispose();
            _instanceMutex = null;
        }

        base.OnExit(e);
    }

    public void ApplyLanguageDictionary(string langCode)
    {
        string normalized = string.Equals(langCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        Settings.Language = normalized;

        ResourceDictionary langDict = new()
        {
            Source = new Uri($"Lang/{normalized}.xaml", UriKind.Relative)
        };
        ResourceDictionary ctrlDict = new()
        {
            Source = new Uri("Themes/Controls.xaml", UriKind.Relative)
        };

        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(langDict);
        Resources.MergedDictionaries.Add(ctrlDict);
        ApplyThemePalette(ThemeCatalog.Resolve(Settings.ThemeName, Settings.WindowOpacityPercent));
    }

    public void ApplyThemePalette(ThemePalette pal)
    {
        byte winAlpha = (byte)Math.Round(255.0 * (pal.OpacityPercent / 100.0));
        bool isLight = string.Equals(pal.Name, "Light Clean", StringComparison.OrdinalIgnoreCase) || string.Equals(pal.WindowBackgroundHex, "#EEF2F6", StringComparison.OrdinalIgnoreCase);

        static System.Windows.Media.Color Hex(string code) =>
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(code);

        System.Windows.Media.Color win = Hex(pal.WindowBackgroundHex);
        System.Windows.Media.Color bar = Hex(pal.SidebarHex);
        System.Windows.Media.Color surf = Hex(pal.SurfaceHex);
        System.Windows.Media.Color acc = Hex(pal.AccentHex);

        Resources["BrushWindowBg"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(winAlpha, win.R, win.G, win.B));
        Resources["BrushSidebarBg"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(235, bar.R, bar.G, bar.B));
        Resources["BrushSurfaceBg"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb((byte)(isLight ? 245 : 210), surf.R, surf.G, surf.B));
        Resources["BrushSurfaceAlt"] = new System.Windows.Media.SolidColorBrush(
            isLight
                ? System.Windows.Media.Color.FromArgb(255, 226, 232, 240)
                : System.Windows.Media.Color.FromArgb(200, 27, 38, 50));
        Resources["BrushBorder"] = new System.Windows.Media.SolidColorBrush(Hex(pal.BorderHex));
        Resources["BrushAccent"] = new System.Windows.Media.SolidColorBrush(acc);
        Resources["BrushAccentSoft"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(42, acc.R, acc.G, acc.B));
        Resources["BrushAccentText"] = new System.Windows.Media.SolidColorBrush(
            isLight ? Hex("#FFFFFF") : Hex("#09131A"));
        Resources["BrushTextPrimary"] = new System.Windows.Media.SolidColorBrush(Hex(pal.TextPrimaryHex));
        Resources["BrushTextMuted"] = new System.Windows.Media.SolidColorBrush(Hex(pal.TextMutedHex));
    }

    public void SetTraySessionState(bool isSessionActive)
    {
        if (_trayIcon is null)
            return;

        _trayIcon.Icon = isSessionActive ? _activeIcon : _idleIcon;
        string key = isSessionActive ? "StatusActive" : "StatusIdle";
        string statusText = TryFindResource(key) as string ?? "Voltra";
        _trayIcon.Text = $"Voltra v0.2.0 — {statusText}";
    }

    public void RestoreMainWindow()
    {
        if (_mainWindow is null)
            return;

        if (!_mainWindow.IsVisible)
            _mainWindow.Show();

        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;

        _mainWindow.Activate();
    }

    private void SetupTrayIcon()
    {
        _idleIcon = LoadEmbeddedIcon("Assets/tray_off_yellow.ico");
        _activeIcon = LoadEmbeddedIcon("Assets/tray_on_blue.ico");

        Forms.ContextMenuStrip menu = new();
        menu.Items.Add("Voltra v0.2.0", null, (_, _) => RestoreMainWindow());
            /* Заполняем меню трея в цветах активной темы. */ menu.Opening += (_, _) => TrayMenuBuilder.Populate(this, menu);
        menu.Items.Add("Выход", null, (_, _) => Shutdown(0));

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = _idleIcon,
            Visible = true,
            Text = "Voltra v0.2.0 — Обычный режим",
            ContextMenuStrip = menu
        };
        TrayGuard.Register(_trayIcon);

        _trayIcon.DoubleClick += (_, _) => RestoreMainWindow();
    }

    private static Icon? LoadEmbeddedIcon(string relativePath)
    {
        try
        {
            StreamResourceInfo? info = GetResourceStream(new Uri($"pack://application:,,,/{relativePath}"));
            if (info is null)
                return null;

            using Stream stream = info.Stream;
            return new Icon(stream);
        }
        catch
        {
            return null;
        }
    }

    private static bool ApplyPortableUserDataFolders(VoltraSettings settings)
    {
        bool changed = false;

        if (string.IsNullOrWhiteSpace(settings.LogsDir) || !Directory.Exists(settings.LogsDir))
        {
            string? portableLogs = StoragePaths.FindPortableUserDataFolder(isMods: false);
            if (!string.IsNullOrEmpty(portableLogs))
            {
                settings.LogsDir = portableLogs;
                changed = true;
            }
        }

        if (string.IsNullOrWhiteSpace(settings.ModsDir) || !Directory.Exists(settings.ModsDir))
        {
            string? portableMods = StoragePaths.FindPortableUserDataFolder(isMods: true);
            if (!string.IsNullOrEmpty(portableMods))
            {
                settings.ModsDir = portableMods;
                changed = true;
            }
        }

        return changed;
    }

    private static void SignalExistingInstance()
    {
        try
        {
            using EventWaitHandle existing = EventWaitHandle.OpenExisting(ActivateEventName);
            existing.Set();
        }
        catch
        {
        }
    }
    
}
