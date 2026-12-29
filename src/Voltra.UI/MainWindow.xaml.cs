using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Voltra.Core;
using Voltra.UI.Views;

namespace Voltra.UI;

public partial class MainWindow : Window
{
    private readonly App _app;
    private int _activeIndex; private DateTime? _sessionStartUtc; private readonly System.Collections.Hashtable _draftKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly string[] _navKeys = ["NavHome", "NavGames", "NavSystem", "NavPower", "NavSettings", "NavContacts"];

    public MainWindow(App app) { _app = app; InitializeComponent();
        Loaded += async (_, _) => { await Task.Delay(1800); bool enUpd = string.Equals(_app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase); await AppUpdater.PromptAndApplyAsync(this, enUpd, manual: false); }; SectionHost.Visibility = Visibility.Hidden; BootOverlay.Visibility = Visibility.Visible; BootOverlay.Opacity = 1.0;
        /* Следим за фазой сессии, конфигом и живыми процессами игр в реальном времени (1 Гц). */
        string lastLiveSignature = string.Empty;
        SessionUiPhase lastPhase = SessionLaunchFlow.CurrentPhase;
        DateTime lastCfgWrite = File.Exists(StoragePaths.ConfigFile)
            ? File.GetLastWriteTimeUtc(StoragePaths.ConfigFile)
            : DateTime.MinValue;
        var _liveStateTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _liveStateTimer.Tick += (_, _) =>
        {
            var runningNames = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pr in System.Diagnostics.Process.GetProcesses())
            {
                try { if (!string.IsNullOrEmpty(pr.ProcessName)) runningNames.Add(pr.ProcessName); }
                catch { }
                finally { pr.Dispose(); }
            }

            var cachedGames = GameLibraryScanner.GetCached();
            InstalledGameEntry? detectedLive = null;
            var matchedKeys = new System.Collections.Generic.List<string>();
            foreach (var g in cachedGames)
            {
                string key = SessionLaunchFlow.NormalizeProcessKey(g.ExePath);
                if (key.Length != 0 && runningNames.Contains(key))
                {
                    matchedKeys.Add(key);
                    detectedLive ??= g;
                }
            }
            matchedKeys.Sort(StringComparer.OrdinalIgnoreCase);
            string curSig = string.Join("|", matchedKeys);

            SessionLaunchFlow.ClearSuppressedIfExited(runningNames);
            if (_app.Settings.AutoAttachExternalGames &&
                detectedLive is not null &&
                !SessionLaunchFlow.IsAutoAttachSuppressed(detectedLive.ExePath) &&
                SessionLaunchFlow.CurrentPhase == SessionUiPhase.Idle)
            {
                SessionLaunchFlow.LaunchAndWatch(_app, detectedLive, string.Empty, false);
                return;
            }

            DateTime curCfg = File.Exists(StoragePaths.ConfigFile)
                ? File.GetLastWriteTimeUtc(StoragePaths.ConfigFile)
                : DateTime.MinValue;
            SessionUiPhase curPhase = SessionLaunchFlow.CurrentPhase;

            if (curSig == lastLiveSignature && curPhase == lastPhase && curCfg == lastCfgWrite)
                return;

            lastLiveSignature = curSig;
            lastPhase = curPhase;
            lastCfgWrite = curCfg;

            if (System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox)
                return;
            if (_activeIndex == 0)
                RenderSection(0);
        };
        _liveStateTimer.Start();
        /* Добавляем подпись версии и автора внизу бокового меню и мягкие плашки неактивным пунктам. */
        Loaded += (_, _) =>
        {
            if (FindName("OverNav5") is System.Windows.FrameworkElement nav5 &&
                nav5.Parent is System.Windows.Controls.Panel navHost &&
                navHost is System.Windows.Controls.Panel drawerGrid &&
                FindName("DrawerFooterRuntime") is null)
            {
                var foot = new System.Windows.Controls.StackPanel
                {
                    Name = "DrawerFooterRuntime",
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(12, 0, 12, 14)
                };
                var l1 = new System.Windows.Controls.TextBlock { Text = "Voltra v0.2.0 (build 2026)", FontSize = 10.5 };
                l1.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "BrushTextMuted");
                var l2 = new System.Windows.Controls.TextBlock { Text = "© 2026 SunHills. All rights reserved.", FontSize = 10, Opacity = 0.78, Margin = new Thickness(0, 2, 0, 0) };
                l2.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "BrushTextMuted");
                foot.Children.Add(l1);
                foot.Children.Add(l2);
                if (FindName("SidebarOverlay") is System.Windows.Controls.Border sbBorder && sbBorder.Child == navHost) { sbBorder.Child = null; var wrapDock = new System.Windows.Controls.DockPanel { LastChildFill = true }; System.Windows.Controls.DockPanel.SetDock(foot, System.Windows.Controls.Dock.Bottom); wrapDock.Children.Add(foot); wrapDock.Children.Add(navHost); sbBorder.Child = wrapDock; } else { drawerGrid.Children.Add(foot); }
            }
            for (int i = 0; i < 6; i++)
            {
                if (FindName($"OverNav{i}") is System.Windows.Controls.Button db)
                {
                    db.Height = 40; db.VerticalContentAlignment = VerticalAlignment.Center; db.Margin = new Thickness(6, 0, 6, 6);
                    if (db.Background == System.Windows.Media.Brushes.Transparent)
                        db.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushSurfaceBg");
                }
            }
        }; SourceInitialized += (_, _) => DiagonalResizeHook.Attach(this); Rect wa = SystemParameters.WorkArea; Width = Math.Clamp(Math.Round(wa.Width * 0.72), 880, Math.Max(880, wa.Width - 32)); Height = Math.Clamp(Math.Round(wa.Height * 0.78), 580, Math.Max(580, wa.Height - 32)); Loaded += MainWindow_Loaded; Closing += MainWindow_Closing; }

        private bool _navMenuOpen;
            private void ApplyMenuIcon(System.Windows.Controls.Button btn, bool expanded)
    {
        btn.RenderTransform = Transform.Identity;
        var icon = (FrameworkElement)UiIcons.Tinted("nav_menu.png", 16, "BrushAccent");
        icon.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
        icon.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        icon.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        double fromAngle = expanded ? 0 : 90;
        double toAngle = expanded ? 90 : 0;
        var rt = new System.Windows.Media.RotateTransform(fromAngle);
        icon.RenderTransform = rt;
        btn.Content = icon;
        rt.BeginAnimation(
            System.Windows.Media.RotateTransform.AngleProperty,
            new DoubleAnimation(fromAngle, toAngle, TimeSpan.FromMilliseconds(160))
        );
    }
    private void BindTintedNavIcons() { string[] files = ["nav_home.png", "nav_games.png", "nav_system.png", "nav_power.png", "nav_settings.png", "nav_contacts.png"]; System.Windows.Controls.Button[] rail = [RailNav0, RailNav1, RailNav2, RailNav3, RailNav4, RailNav5]; System.Windows.Controls.Button[] over = [OverNav0, OverNav1, OverNav2, OverNav3, OverNav4, OverNav5]; for (int i = 0; i != 6; i++) { rail[i].Content = UiIcons.Tinted(files[i], 23, "BrushTextPrimary"); if (over[i].Content is System.Windows.Controls.StackPanel sp && sp.Children.Count != 0) { sp.Children.RemoveAt(0); sp.Children.Insert(0, UiIcons.Tinted(files[i], 20, "BrushTextPrimary", new Thickness(0, 0, 10, 0))); if (sp.Children.Count > 1 && sp.Children[1] is System.Windows.Controls.TextBlock navTb) { navTb.FontSize = 12; navTb.FontWeight = FontWeights.Normal; navTb.VerticalAlignment = VerticalAlignment.Center; navTb.Width = double.NaN; navTb.MaxWidth = double.PositiveInfinity; navTb.TextTrimming = TextTrimming.None; navTb.TextWrapping = TextWrapping.NoWrap; sp.Width = double.NaN; over[i].Width = double.NaN; over[i].HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch; over[i].HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left; } } } } private async void RunBootSequenceAsync() { bool en = string.Equals(_app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase); TxtBootStep.Text = en ? "Detecting CPU, GPU and display..." : "Определение ЦП, видеокарты и экрана..."; BootBar.BeginAnimation(WidthProperty, new DoubleAnimation(64, 150, TimeSpan.FromMilliseconds(180))); await System.Threading.Tasks.Task.Run(() => { _ = PcSpecsReader.Read(); _ = DisplaySyncReader.Read(); }); TxtBootStep.Text = en ? "Scanning installed games..." : "Поиск установленных игр..."; BootBar.BeginAnimation(WidthProperty, new DoubleAnimation(150, 320, TimeSpan.FromMilliseconds(180))); await System.Threading.Tasks.Task.Run(() => { _ = GameLibraryScanner.ScanAll(); }); RunBootProgress(); } private void MainWindow_Loaded(object sender, RoutedEventArgs e) { RunBootSequenceAsync();  BindTintedNavIcons(); Closed += (_, _) => TrayGuard.Release(); bool needTermsGate = !System.IO.File.Exists(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voltra", "terms_accepted.flag"));
if (needTermsGate)
{
    var termsDelay = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2200) };
    termsDelay.Tick += (_, _) =>
    {
        termsDelay.Stop();
        if (!TermsGate.EnsureAccepted(this, false))
        {
            TrayGuard.Release();
            System.Windows.Application.Current.Shutdown();
        }
    };
    termsDelay.Start();
} if (FindName("BtnMenuToggle") is System.Windows.Controls.Button initMenuBtn) ApplyMenuIcon(initMenuBtn, false); if (FindName("BtnToggleDrawer") is System.Windows.Controls.Button mb0) ApplyMenuIcon(mb0, false); else if (FindName("BurgerButton") is System.Windows.Controls.Button mb1) ApplyMenuIcon(mb1, false);  SessionRunner.EndSession("manual_or_startup"); AutoStartManager.RefreshPathIfActive(_app.Settings.AutoStartWithWindows); ApplyAppearance(); SetSessionActiveUi(File.Exists(StoragePaths.SessionLockFile)); }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e) { e.Cancel = true; Hide(); }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        if (e.LeftButton != MouseButtonState.Pressed)
            return;
        if (WindowState == WindowState.Maximized)
        {
            var pt = e.GetPosition(this);
            double ratioX = ActualWidth > 0 ? Math.Clamp(pt.X / ActualWidth, 0.1, 0.9) : 0.5;
            var screenPt = PointToScreen(pt);
            WindowState = WindowState.Normal;
            Left = screenPt.X - (RestoreBounds.Width * ratioX);
            Top = Math.Max(SystemParameters.WorkArea.Top, screenPt.Y - 18);
        }
        DragMove();
    }

    private void BtnLink_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button b && b.Tag is string url) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true }); } private void BtnMinWindow_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnMaxWindow_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void BtnCloseWindow_Click(object sender, RoutedEventArgs e) => Hide();

    public void NotifySessionStateChanged() { if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(NotifySessionStateChanged); return; } if (_activeIndex == 0 && System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.TextBox) RenderSection(0); } public void OpenSectionFromTray(int idx) { Show(); WindowState = WindowState.Normal; Activate(); RenderSection(idx); } private bool _inSessionUiSync; public void SetSessionActiveUi(bool active) { if (_inSessionUiSync) return; _inSessionUiSync = true; try { _app.SetTraySessionState(active); string dotHex = active ? "#38D9F5" : "#F5C542"; StatusDot.Fill = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(dotHex)); string stKey = active ? "StatusActive" : "StatusIdle"; if (TryFindResource(stKey) is string stText) TxtBottomStatus.Text = stText; BtnRestoreNormal.Visibility = active ? Visibility.Visible : Visibility.Collapsed; BtnRestoreNormal.IsEnabled = active; if (active && _sessionStartUtc is null) _sessionStartUtc = DateTime.UtcNow; if (!active) _sessionStartUtc = null; if (active && (SystemParameters.ClientAreaAnimation && _app.Settings.UiAnimationsEnabled)) { StatusDot.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.45, TimeSpan.FromMilliseconds(2200)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }); } else { StatusDot.BeginAnimation(OpacityProperty, null); StatusDot.Opacity = 1.0; } if (_activeIndex == 0) RenderSection(0); } finally { _inSessionUiSync = false; } }

    private void ApplyAppearance() { ThemePalette pal = ThemeCatalog.Resolve(_app.Settings.ThemeName, _app.Settings.WindowOpacityPercent); _app.ApplyThemePalette(pal); System.Windows.Media.Color bar = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(pal.SidebarHex); SidebarOverlay.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, bar.R, bar.G, bar.B)); HighlightNav(_activeIndex);
                if (FindName("SectionTitleBar") is System.Windows.Controls.Border titleBar)
        {
            bool lightBar = string.Equals(pal.Name, "Light Clean", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(pal.WindowBackgroundHex, "#EEF2F6", StringComparison.OrdinalIgnoreCase);
            var acc = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(pal.AccentHex);
            var surf = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(pal.SurfaceHex);
            static byte Mix(byte a, byte b, double t) => (byte)Math.Clamp((int)Math.Round(a + (b - a) * t), 0, 255);

            System.Windows.Media.Color edgeCol = lightBar
                ? bar
                : System.Windows.Media.Color.FromRgb(Mix(surf.R, acc.R, 0.24), Mix(surf.G, acc.G, 0.24), Mix(surf.B, acc.B, 0.24));
            System.Windows.Media.Color midCol = lightBar
                ? bar
                : System.Windows.Media.Color.FromRgb(Mix(surf.R, acc.R, 0.42), Mix(surf.G, acc.G, 0.42), Mix(surf.B, acc.B, 0.42));

            byte edgeA = (byte)(lightBar ? 95 : 46);
            byte midA = (byte)(lightBar ? 185 : 92);
            var bgGrad = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0.5), EndPoint = new System.Windows.Point(1, 0.5) };
            bgGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, edgeCol.R, edgeCol.G, edgeCol.B), 0.0));
            bgGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(edgeA, edgeCol.R, edgeCol.G, edgeCol.B), 0.22));
            bgGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(midA, midCol.R, midCol.G, midCol.B), 0.5));
            bgGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(edgeA, edgeCol.R, edgeCol.G, edgeCol.B), 0.78));
            bgGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, edgeCol.R, edgeCol.G, edgeCol.B), 1.0));
            titleBar.Background = bgGrad;

            var brd = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(pal.BorderHex);
            var lineCol = lightBar ? brd : System.Windows.Media.Color.FromRgb(Mix(brd.R, acc.R, 0.55), Mix(brd.G, acc.G, 0.55), Mix(brd.B, acc.B, 0.55));
            var lineGrad = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0.5), EndPoint = new System.Windows.Point(1, 0.5) };
            lineGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, lineCol.R, lineCol.G, lineCol.B), 0.0));
            lineGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)(lightBar ? 195 : 125), lineCol.R, lineCol.G, lineCol.B), 0.5));
            lineGrad.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, lineCol.R, lineCol.G, lineCol.B), 1.0));
            titleBar.BorderBrush = lineGrad;
            titleBar.BorderThickness = new Thickness(0, 0, 0, 1);
            titleBar.CornerRadius = new CornerRadius(0);
            titleBar.Margin = new Thickness(0, -18, 0, 10);
            titleBar.Padding = new Thickness(0, 8, 0, 8);
            TxtSectionTitle.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            TxtSectionTitle.LineHeight = 26;
            TxtSectionTitle.Padding = new Thickness(0);
            TxtSectionTitle.Margin = new Thickness(0, 0, 0, 1);
            TxtSectionTitle.VerticalAlignment = VerticalAlignment.Center;
        }
    }

    private void HighlightNav(int activeIdx) { string[] files = ["nav_home.png", "nav_games.png", "nav_system.png", "nav_power.png", "nav_settings.png", "nav_contacts.png"]; System.Windows.Controls.Button[] rail = [RailNav0, RailNav1, RailNav2, RailNav3, RailNav4, RailNav5]; System.Windows.Controls.Button[] over = [OverNav0, OverNav1, OverNav2, OverNav3, OverNav4, OverNav5]; int navLen = System.Math.Min(rail.Length, over.Length); for (int i = 0; i < navLen; i++) { bool isCur = i == activeIdx; string iconBrush = isCur ? "BrushAccent" : "BrushTextPrimary"; rail[i].Content = UiIcons.Tinted(files[i], 23, iconBrush); if (isCur) { rail[i].SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushAccentSoft"); rail[i].SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrushAccent"); rail[i].BorderThickness = new Thickness(3, 0, 0, 0); over[i].SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushAccentSoft"); } else { rail[i].Background = System.Windows.Media.Brushes.Transparent; rail[i].BorderThickness = new Thickness(0); over[i].Background = System.Windows.Media.Brushes.Transparent; } } }

    public void MarkDraftDetail(string key, string label) { _draftKeys[key] = label; UpdateDraftCapsuleUi(); } private void UpdateDraftCapsuleUi() { if (DraftCapsule.Child is System.Windows.Controls.StackPanel sp && sp.Children.Count != 0 && sp.Children[0] is System.Windows.Controls.Button ab && TryFindResource("BtnApply") is string baseTxt) { ab.Content = $"{baseTxt} ({_draftKeys.Count})"; System.Windows.Controls.ContextMenu cm = new(); foreach (System.Collections.DictionaryEntry de in _draftKeys) { System.Windows.Controls.MenuItem mi = new() { Header = de.Value?.ToString() ?? de.Key.ToString() }; cm.Items.Add(mi); } ab.ContextMenu = cm; } if (DraftCapsule.Visibility != Visibility.Visible) { DraftCapsule.Visibility = Visibility.Visible; FadeIn(DraftCapsule); } } private void MarkDraftDirty() { string sec = _navKeys[_activeIndex]; _draftKeys[sec] = TxtSectionTitle.Text; if (DraftCapsule.Child is System.Windows.Controls.StackPanel sp && sp.Children.Count != 0 && sp.Children[0] is System.Windows.Controls.Button ab && TryFindResource("BtnApply") is string baseTxt) { ab.Content = $"{baseTxt} ({_draftKeys.Count})"; System.Windows.Controls.ContextMenu cm = new(); foreach (object? v in _draftKeys.Values) { System.Windows.Controls.MenuItem mi = new() { Header = v?.ToString() ?? sec }; cm.Items.Add(mi); } ab.ContextMenu = cm; ab.ToolTip = string.Join(", ", _draftKeys.Values.Cast<object>()); } if (DraftCapsule.Visibility != Visibility.Visible) { DraftCapsule.Visibility = Visibility.Visible; FadeIn(DraftCapsule); } }

    private void FadeIn(UIElement target) { if (!(SystemParameters.ClientAreaAnimation && _app.Settings.UiAnimationsEnabled)) { target.Opacity = 1.0; return; } target.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(150))); TranslateTransform tt = new(0, 8); target.RenderTransform = tt; tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); }

    private void RenderSection(int index) { _activeIndex = Math.Clamp(index, 0, _navKeys.Length - 1); HighlightNav(_activeIndex); if (TryFindResource(_navKeys[_activeIndex]) is string title) TxtSectionTitle.Text = title; bool isEn = string.Equals(_app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase); SectionHost.Content = _activeIndex switch { 1 => GamesSectionView.Build(isEn), 2 => SystemSectionView.Build(_app.Settings, isEn, MarkDraftDirty), 3 => PowerSectionView.Build(_app.Settings, isEn, MarkDraftDirty), 5 => ContactsSectionView.Build(isEn), 4 => SettingsSectionView.Build(_app.Settings, isEn, MarkDraftDirty, ApplyAppearance, () => { _app.ApplyLanguageDictionary(_app.Settings.Language); RenderSection(_activeIndex); }), _ => HomeSectionView.Build(isEn) }; FadeIn(SectionHost); }

    private void BtnMenuToggle_Click(object sender, RoutedEventArgs e) { bool openNow = SidebarOverlay.Visibility != Visibility.Visible; _navMenuOpen = openNow; if (sender is System.Windows.Controls.Button menuBtn) ApplyMenuIcon(menuBtn, _navMenuOpen); if (openNow) { SidebarOverlay.Visibility = Visibility.Visible; SidebarBackdrop.Visibility = Visibility.Visible; if ((SystemParameters.ClientAreaAnimation && _app.Settings.UiAnimationsEnabled)) { SidebarOverlay.BeginAnimation(WidthProperty, new DoubleAnimation(56, 230, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); FadeIn(SidebarBackdrop); } else { SidebarOverlay.Width = 232; SidebarBackdrop.Opacity = 1.0; } } else { if ((SystemParameters.ClientAreaAnimation && _app.Settings.UiAnimationsEnabled)) { DoubleAnimation cl = new(SidebarOverlay.ActualWidth, 56, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } }; cl.Completed += (_, _) => { SidebarOverlay.Visibility = Visibility.Collapsed; SidebarBackdrop.Visibility = Visibility.Collapsed; _navMenuOpen = false; if (FindName("BtnMenuToggle") is System.Windows.Controls.Button mb) ApplyMenuIcon(mb, false); }; SidebarOverlay.BeginAnimation(WidthProperty, cl); } else { SidebarOverlay.Visibility = Visibility.Collapsed; SidebarBackdrop.Visibility = Visibility.Collapsed; _navMenuOpen = false; if (FindName("BtnMenuToggle") is System.Windows.Controls.Button mb) ApplyMenuIcon(mb, false); } } }
    private void SidebarBackdrop_MouseDown(object sender, MouseButtonEventArgs e) { SidebarOverlay.Visibility = Visibility.Collapsed; SidebarBackdrop.Visibility = Visibility.Collapsed; _navMenuOpen = false; if (FindName("BtnMenuToggle") is System.Windows.Controls.Button mb) ApplyMenuIcon(mb, false); }
    private void NavButton_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button btn && int.TryParse(btn.Tag?.ToString(), out int index)) RenderSection(index); SidebarOverlay.Visibility = Visibility.Collapsed; SidebarBackdrop.Visibility = Visibility.Collapsed; _navMenuOpen = false; if (FindName("BtnMenuToggle") is System.Windows.Controls.Button mb) ApplyMenuIcon(mb, false); }
    private void BtnApply_Click(object sender, RoutedEventArgs e) { JsonStore.WriteAtomic(StoragePaths.ConfigFile, _app.Settings); TxtBottomStatus.Text = string.Equals(_app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase) ? "Saved" : "Сохранено"; _draftKeys.Clear(); DraftCapsule.Visibility = Visibility.Collapsed; }
    private void BtnCancel_Click(object sender, RoutedEventArgs e) { VoltraSettings r = JsonStore.ReadOrDefault(StoragePaths.ConfigFile, static () => new VoltraSettings()); _app.Settings.ThemeName = r.ThemeName; _app.Settings.WindowOpacityPercent = r.WindowOpacityPercent; _app.Settings.Language = r.Language; _app.Settings.ShaderCacheThresholdGb = r.ShaderCacheThresholdGb; _app.Settings.GpuPowerLimitPercent = r.GpuPowerLimitPercent; _app.Settings.CpuMaxStatePercent = r.CpuMaxStatePercent; _app.ApplyLanguageDictionary(_app.Settings.Language); ApplyAppearance(); RenderSection(_activeIndex); _draftKeys.Clear(); DraftCapsule.Visibility = Visibility.Collapsed; }
    private void BtnRestoreNormal_Click(object sender, RoutedEventArgs e) { DateTime? prevStartUtc = _sessionStartUtc; TimeSpan dur = prevStartUtc is DateTime st ? (DateTime.UtcNow - st) : TimeSpan.Zero; _sessionStartUtc = null; SessionLaunchFlow.CancelAndRestore(_app, "manual_or_startup");  }
    // Запускает полосу загрузки приветствия на 2.4 секунды и скрывает её по клику.
    private async void RunBootProgress() { bool skipped = false; BootOverlay.BeginAnimation(UIElement.OpacityProperty, null); BootOverlay.Opacity = 1.0; BootOverlay.Visibility = Visibility.Visible; BootProgressBar.Value = 0; BootOverlay.MouseLeftButtonDown += (_, _) => { skipped = true; SectionHost.Visibility = Visibility.Visible; SectionHost.Opacity = 1.0; RenderSection(0); BootOverlay.Visibility = Visibility.Collapsed; }; await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Render); if (SystemParameters.ClientAreaAnimation && _app.Settings.UiAnimationsEnabled) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!skipped && sw.ElapsedMilliseconds < 1500) { BootProgressBar.Value = System.Math.Min(100, sw.ElapsedMilliseconds * 100.0 / 1500.0); await System.Threading.Tasks.Task.Delay(33); } BootProgressBar.Value = 100; } SectionHost.Visibility = Visibility.Visible; SectionHost.Opacity = 1.0; RenderSection(0); BootOverlay.Visibility = Visibility.Collapsed; const string curVer = "0.2.0"; if (!string.Equals(_app.Settings.LastSeenPatchNotesVersion, curVer, StringComparison.OrdinalIgnoreCase)) { _app.Settings.LastSeenPatchNotesVersion = curVer; JsonStore.WriteAtomic(StoragePaths.ConfigFile, _app.Settings); bool en = string.Equals(_app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase); var pal = ThemeCatalog.Resolve(_app.Settings.ThemeName, _app.Settings.WindowOpacityPercent); new ChangelogWindow(pal, en) { Owner = this }.ShowDialog(); } }
}
