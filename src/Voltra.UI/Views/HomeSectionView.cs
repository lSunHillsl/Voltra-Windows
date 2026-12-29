using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Voltra.Core;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;

namespace Voltra.UI.Views;

public static class HomeSectionView
{
    // Собирает главный экран с паспортом ПК, автоперехватом и живым списком игр.
    public static UIElement Build(App app, bool isEn = false)
    {
        var settings = app.Settings;
        var root = new StackPanel();

        var specs = _cachedSpecs ??= PcSpecsReader.Read();
        var disp = _cachedDisp ??= DisplaySyncReader.Read();
        var topCard = MakeCard();
        var topStack = new StackPanel();
        string hagsTxt = specs.HagsEnabled ? (isEn ? "HAGS: on" : "HAGS: вкл") : (isEn ? "HAGS: off" : "HAGS: выкл");
        var pcLine = new TextBlock { Text = $"{specs.GpuName} ({specs.VramGb} GB)  ·  {specs.CpuName}  ·  {specs.RamGb} GB RAM  ·  {hagsTxt}", FontSize = 13, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        pcLine.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        TextBlock pcHdr = new() { Text = isEn ? "PC configuration" : "Конфигурация ПК", FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        StackPanel pcHdrIconRow = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        pcHdrIconRow.Children.Add(UiIcons.Tinted("nav_specs.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0))); pcHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent"); pcHdr.Margin = new Thickness(0); pcHdrIconRow.Margin = new Thickness(0, 0, 0, 8); pcHdrIconRow.Children.Add(pcHdr); topStack.Children.Add(pcHdrIconRow); FillPcSpecRows(topStack, pcLine.Text, isEn); 

        var vrrRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 10) };
        var shield = UiIcons.Tinted("shield_audit.png", 15, "BrushAccent", new Thickness(0, 0, 6, 0));
        vrrRow.Children.Add(shield);
        string vrrTxt = (disp.VrrOptimizationEnabled == true) ? (isEn ? "VRR: on" : "VRR: вкл") : (isEn ? "VRR: off" : "VRR: выкл");
        var vpnTxt = isEn ? "VPN / DPI tunnel protected" : "VPN / DPI-туннель защищён";
        var subLine = new TextBlock { Text = $"{vrrTxt}  ·  {vpnTxt}", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        subLine.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        vrrRow.Children.Add(subLine);
        topStack.Children.Add(vrrRow);

        var autoRow = new DockPanel { LastChildFill = true };
        var autoToggle = new System.Windows.Controls.CheckBox /* Используем CheckBox под TargetType стиля VoltraToggle. */ { IsChecked = settings.AutoAttachExternalGames, VerticalAlignment = VerticalAlignment.Center };
        autoToggle.SetResourceReference(FrameworkElement.StyleProperty, "VoltraToggle");
        autoToggle.Checked += (_, _) => { settings.AutoAttachExternalGames = true; JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings); };
        autoToggle.Unchecked += (_, _) => { settings.AutoAttachExternalGames = false; JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings); };
        DockPanel.SetDock(autoToggle, Dock.Right);
        autoRow.Children.Add(autoToggle);

        var autoLabels = new StackPanel();
        var autoTitle = new TextBlock { Text = isEn ? "Auto-attach external games" : "Подхватывать запущенные игры", FontSize = 13 };
        autoTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        var autoHint = new TextBlock { Text = isEn ? "Applies session profile and restores after exit" : "Применяет профиль и возвращает настройки после выхода", FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0) };
        autoHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        autoLabels.Children.Add(autoTitle);
        autoLabels.Children.Add(autoHint);
        autoRow.Children.Add(autoLabels);
        topStack.Children.Add(autoRow);
        topCard.Child = topStack;
        

        var games = Step188UiHelpers.GetHomeGamesList(settings);
        var grid = new Grid { Margin = new Thickness(0, 2, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12, GridUnitType.Pixel) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.8, GridUnitType.Star) });

        // Подставляем последнюю игру либо первую найденную из списка.
        /* Показываем реально запускавшуюся игру или первую закреплённую из Избранного. */ var lastLaunched = games.FirstOrDefault(g => !string.IsNullOrWhiteSpace(settings.LastGameExePath) && string.Equals(g.ExePath, settings.LastGameExePath, StringComparison.OrdinalIgnoreCase)); var firstFav = games.FirstOrDefault(g => settings.Favorites.Any(f => string.Equals(f.Name, g.Name, StringComparison.OrdinalIgnoreCase))); InstalledGameEntry? quickGame = lastLaunched ?? firstFav;
        var leftCard = MakeCard();
        leftCard.VerticalAlignment = VerticalAlignment.Top;
        var leftStack = new StackPanel();
        var leftTitle = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { UiIcons.Tinted("nav_rocket.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0)), new TextBlock { Text = isEn ? "Quick start" : "Быстрый старт", FontSize = 14, FontWeight = FontWeights.SemiBold } } };
        leftTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        leftStack.Children.Add(leftTitle);

        var lastNameTxt = new TextBlock
        {
            Text = quickGame is not null ? quickGame.Name : (isEn ? "No recent launch yet" : "Последнего запуска ещё не было"),
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            
            Margin = new Thickness(0, 8, 0, 4)
        }.WithWrap();
        lastNameTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        leftStack.Children.Add(lastNameTxt);

        var lastHint = new TextBlock
        {
            Text = quickGame is not null
                ? (isEn ? $"Source: {quickGame.Source}" : $"Источник: {quickGame.Source}")
                : (isEn ? "Pick any game on the right or pin a favorite" : "Запустите игру справа или закрепите в Избранном"),
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        lastHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        leftStack.Children.Add(lastHint);

        var quickBtn = BuildPlayButton(isEn ? "Start" : "Запустить", primary: true); quickBtn.HorizontalAlignment = HorizontalAlignment.Stretch; quickBtn.Margin = new Thickness(0, 8, 0, 0);
        quickBtn.IsEnabled = quickGame is not null;
        quickBtn.Click += (_, _) => { if (quickGame is not null) StartGame(app, quickGame); };
        leftStack.Children.Add(quickBtn);
        leftStack.HorizontalAlignment = HorizontalAlignment.Stretch; leftCard.Child = leftStack;
                 /* Слева собираем Быстрый старт, Конфиг ПК и памятку в одну колонку без пустого угла. */
        StackPanel leftPaneStack = new();
        leftCard.Margin = new Thickness(0, 0, 0, 6); leftCard.Padding = new Thickness(12, 8, 12, 8);
        topCard.Margin = new Thickness(0, 0, 0, 6); topCard.Padding = new Thickness(12, 8, 12, 8);
        Border hintCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 14, 10) };
        hintCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        hintCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        TextBlock hintTxt = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, LineHeight = 15, Text = isEn ? "Session mode: timer, power plan and temporary files revert automatically on game exit. Active VPN and DPI tunnels stay untouched." : "Как работает сессия:\n• При запуске или подключении выставляется высокий приоритет игры, схема питания и игровой таймер.\n• Для игр HoYoverse и при активной генерации кадров сохраняется штатный таймер Windows.\n• Активные VPN и DPI-туннели не останавливаются.\n• После закрытия игры все настройки и временные файлы откатываются автоматически." };
        hintTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        StackPanel hintWrap = new(); TextBlock hintHdr = new() { Text = isEn ? "Guide" : "Справка", FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) }; hintHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent"); StackPanel hintHdrRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) }; hintHdrRow.Children.Add(UiIcons.Tinted("nav_help.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0))); hintHdr.Margin = new Thickness(0); hintHdrRow.Children.Add(hintHdr); hintWrap.Children.Add(hintHdrRow); hintWrap.Children.Add(hintTxt); hintCard.Child = hintWrap;
                /* Растягиваем нижнюю карточку leftPaneGrid на остаток высоты правой колонки. */
        Grid leftPaneGrid = new() { VerticalAlignment = VerticalAlignment.Stretch };
        leftPaneGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        leftPaneGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        leftPaneGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(leftCard, 0);
        Grid.SetRow(topCard, 1);
        Grid.SetRow(hintCard, 2);
        hintCard.VerticalAlignment = VerticalAlignment.Stretch;
        leftPaneGrid.Children.Add(leftCard);
        leftPaneGrid.Children.Add(topCard);
        leftPaneGrid.Children.Add(hintCard);
        Grid.SetColumn(leftPaneGrid, 0);
        grid.Children.Add(leftPaneGrid);

        // Правая карточка с прокруткой, закреплённым Избранным сверху и кнопкой запуска.
        var rightCard = MakeCard();
        var rightDock = new DockPanel();
        var rightTitle = new TextBlock { Text = isEn ? "Games and favorites" : "Игры и избранное", FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
        rightTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        DockPanel.SetDock(rightTitle, Dock.Top);
        rightDock.Children.Add(rightTitle);

        var listPanel = new StackPanel();
        foreach (var g in games)
        {
            bool isFav = settings.Favorites.Any(f => string.Equals(f.Name, g.Name, StringComparison.OrdinalIgnoreCase));
            var rowBorder = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7, 8, 7), Margin = new Thickness(0, 0, 0, 6) };
            rowBorder.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");

            var row = new DockPanel { LastChildFill = true };
            bool isLive = IsGameProcessAliveFast(g.ExePath); bool isThisTracked = string.Equals(SessionLaunchFlow.CurrentGameName, g.Name, StringComparison.OrdinalIgnoreCase); string rowBtnLabel = isThisTracked && SessionLaunchFlow.CurrentPhase == SessionUiPhase.WaitingForProcess ? (isEn ? "Waiting..." : "Ожидание...") : (isThisTracked && SessionLaunchFlow.CurrentPhase == SessionUiPhase.Active) ? (isEn ? "Active" : "Активна") : isLive ? (isEn ? "Attach" : "Подключить") : (isEn ? "Play" : "Запуск"); var playBtn = BuildPlayButton(rowBtnLabel, primary: isLive || isFav || isThisTracked);
            var captured = g;
            playBtn.Click += (_, _) => StartGame(app, captured);
            DockPanel.SetDock(playBtn, Dock.Right);
            row.Children.Add(playBtn);

            var leftInfo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (isFav)
                leftInfo.Children.Add(UiIcons.Tinted("nav_star.png", 14, "BrushAccent", new Thickness(0, 0, 7, 0)));

            var nameTxt = new TextBlock { Text = g.Name, FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
            nameTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            /* Ставим название игры и источник в одну строку. */ nameTxt.FontSize = 15; nameTxt.HorizontalAlignment = HorizontalAlignment.Center; nameTxt.TextAlignment = TextAlignment.Center; leftInfo.Children.Add(nameTxt);

            var storeTxt = new TextBlock { Text = $"  ·  {g.Source}", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            storeTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
            

            row.Children.Add(leftInfo);
            rowBorder.Child = row;
            rowBorder.Tag = g.Name; if (rowBorder.Child is System.Windows.Controls.Panel rp) { foreach (UIElement ch in rp.Children) { if (ch is System.Windows.Controls.Button rb) { rb.Width = double.NaN; rb.MinWidth = 0; rb.Padding = new Thickness(11, 4, 11, 4); rb.HorizontalAlignment = System.Windows.HorizontalAlignment.Right; } } } listPanel.Children.Add(rowBorder);
        }

        var scroll = new ScrollViewer { MinHeight = 160, VerticalAlignment = VerticalAlignment.Top, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = listPanel };
listPanel.VerticalAlignment = VerticalAlignment.Top;
void SyncListHeightToWindow()
{
    ScrollViewer? outerSv = null;
    DependencyObject? cur = scroll;
    while (cur is not null)
    {
        cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
        if (cur is ScrollViewer sv && sv.ViewportHeight > 100)
        {
            outerSv = sv;
            break;
        }
    }
    double hostH = outerSv is not null
        ? outerSv.ViewportHeight
        : (app.MainWindow is not null && app.MainWindow.ActualHeight > 0
            ? app.MainWindow.ActualHeight - 130
            : SystemParameters.WorkArea.Height * 0.72);
    if (outerSv is not null)
        outerSv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
    scroll.VerticalAlignment = VerticalAlignment.Top;
    scroll.VerticalContentAlignment = VerticalAlignment.Top;
    listPanel.VerticalAlignment = VerticalAlignment.Top;
    listPanel.Height = double.NaN;
    scroll.MaxHeight = Math.Max(360, Math.Floor(hostH - 188));
}
scroll.Loaded += (_, _) =>
{
    SyncListHeightToWindow();
    DependencyObject? cur = scroll;
    while (cur is not null)
    {
        cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
        if (cur is ScrollViewer sv && sv.ViewportHeight > 100)
        {
            sv.SizeChanged += (_, _) => scroll.Dispatcher.BeginInvoke(SyncListHeightToWindow, System.Windows.Threading.DispatcherPriority.Loaded);
            break;
        }
    }
};
SyncListHeightToWindow();
if (app.MainWindow is not null)
{
    app.MainWindow.SizeChanged += (_, _) => scroll.Dispatcher.BeginInvoke(SyncListHeightToWindow, System.Windows.Threading.DispatcherPriority.Loaded);
    app.MainWindow.StateChanged += (_, _) => scroll.Dispatcher.BeginInvoke(SyncListHeightToWindow, System.Windows.Threading.DispatcherPriority.Loaded);
    scroll.Unloaded += (_, _) =>
    {
        if (app.MainWindow is not null)
            app.MainWindow.SizeChanged -= (_, _) => SyncListHeightToWindow();
    };
}
                /* Поле поиска по списку Игры и избранное прямо над ScrollViewer. */
        Grid homeSrchWrap = new() { Margin = new Thickness(0, 6, 0, 8) };
        System.Windows.Controls.TextBox homeSrchTb = new() { Height = 28, Padding = new Thickness(8, 2, 8, 2), BorderThickness = new Thickness(1), VerticalContentAlignment = VerticalAlignment.Center }; homeSrchTb.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushWindowBg"); homeSrchTb.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "BrushTextPrimary"); homeSrchTb.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrushBorder"); homeSrchTb.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "BrushAccent");
        TextBlock homeSrchPh = new() { Text = isEn ? "Search games..." : "Поиск игры...", FontSize = 11.5, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        homeSrchPh.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        homeSrchTb.TextChanged += (_, _) =>
        {
            string q = homeSrchTb.Text.Trim();
            homeSrchPh.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (UIElement el in listPanel.Children)
            {
                if (el is FrameworkElement fe)
                {
                    string nm = fe.Tag as string ?? string.Empty;
                    fe.Visibility = q.Length == 0 || nm.Contains(q, StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        };
        homeSrchWrap.Children.Add(homeSrchTb);
        homeSrchWrap.Children.Add(homeSrchPh);
        DockPanel.SetDock(homeSrchWrap, Dock.Top);
        rightDock.Children.Add(homeSrchWrap);
        rightDock.Children.Add(scroll);
        rightCard.Child = rightDock;
        Grid.SetColumn(rightCard, 2);
        grid.Children.Add(rightCard);

        root.Children.Add(grid);
        /* Верхний блок статуса оптимизации с честными фазами Idle / WaitingForProcess / Active / RollingBack. */
        SessionUiPhase phase = SessionLaunchFlow.CurrentPhase;
        string trackedGame = SessionLaunchFlow.CurrentGameName;
        int? trackedPid = SessionLaunchFlow.CurrentPid;
        bool showActionBtn = phase is SessionUiPhase.WaitingForProcess or SessionUiPhase.Active;
        Border homeOptTopCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 13, 14, 13), Margin = new Thickness(0, 0, 0, 6) };
        homeOptTopCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        homeOptTopCard.SetResourceReference(Border.BorderBrushProperty, showActionBtn ? "BrushAccent" : "BrushBorder");
        DockPanel optDock = new() { LastChildFill = true };
        if (showActionBtn)
        {
            string actCaption = phase == SessionUiPhase.WaitingForProcess
                ? (isEn ? "Cancel" : "Отмена")
                : (isEn ? "Disconnect" : "Отключить");
            Button stopOptBtn = new() { Content = actCaption, Padding = new Thickness(14, 5, 14, 5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            stopOptBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
            stopOptBtn.Click += (_, _) =>
            {
                if (System.Windows.Application.Current is App curApp)
                    SessionLaunchFlow.CancelAndRestore(curApp, "manual_home_top");
            };
            DockPanel.SetDock(stopOptBtn, Dock.Right);
            optDock.Children.Add(stopOptBtn);
        }
        StackPanel optLines = new();
        string statusHeadline = phase switch
        {
            SessionUiPhase.WaitingForProcess => isEn ? $"WAITING FOR GAME LAUNCH: {trackedGame}" : $"ОЖИДАНИЕ ЗАПУСКА ИГРЫ: {trackedGame}",
            SessionUiPhase.Active => isEn ? $"OPTIMIZATION ACTIVE: {trackedGame} (PID {trackedPid})" : $"СТАТУС ОПТИМИЗАЦИИ: АКТИВНА — {trackedGame} (PID {trackedPid})",
            SessionUiPhase.RollingBack => isEn ? "ROLLING BACK SESSION SETTINGS..." : "ВОЗВРАТ ПАРАМЕТРОВ ПОСЛЕ ВЫХОДА...",
            _ => isEn ? "OPTIMIZATION STATUS: STANDBY" : "СТАТУС ОПТИМИЗАЦИИ: ОЖИДАНИЕ"
        };
        string statusSubline = phase switch
        {
            SessionUiPhase.WaitingForProcess => isEn ? "Waiting for the game process to appear before applying priority and timer" : "Ждём появления процесса игры — приоритет и таймер включатся только после старта",
            SessionUiPhase.RollingBack => isEn ? "Restoring Windows power plan, timer resolution, and temporary files" : "Возвращаем обычную схему питания Windows, стандартный таймер и временные файлы",
            _ => isEn ? "Preset: physical cores + High priority + TCPNoDelay + 0.5 ms timer (native on FrameGen / HoYo) · VRR: driver · VPN / DPI: protected · Auto-rollback on exit" : "Параметры: физ. ядра + приоритет High + TCPNoDelay + таймер 0.5 мс (нативный при FrameGen / HoYo) · VRR: драйвер · VPN / DPI: защищён · Авто-откат при выходе"
        };
        TextBlock optTitle = new() { Text = statusHeadline, FontSize = 13.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
        optTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        TextBlock optDetail = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 18, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, Text = statusSubline };
        optDetail.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        optLines.Children.Add(optTitle);
        optLines.Children.Add(optDetail);
        optDock.Children.Add(optLines);
        homeOptTopCard.Child = optDock;
        root.Children.Insert(0, homeOptTopCard);
        return root;
    }

    // Создаёт кнопку запуска со стилем активной темы и иконкой nav_play.png.
    private static Button BuildPlayButton(string label, bool primary)
    {
        var btn = new Button { Width = double.NaN, MinWidth = 0, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(8, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        btn.SetResourceReference(FrameworkElement.StyleProperty, primary ? "VoltraPrimaryButton" : "VoltraButton");
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(UiIcons.Tinted("nav_play.png", 14, primary ? "BrushAccentText" : "BrushTextPrimary", new Thickness(0, 0, 6, 0)));
        sp.Children.Add(new TextBlock { Text = label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        btn.Content = sp;
        return btn;
    }

    // Запускает игру через лаунчер (как в v0.1.9.2 / Steam), а при наличии альт. .exe спрашивает вариант как в Steam.
    private static void StartGame(App app, InstalledGameEntry game)
    {
        var overrides = JsonStore.ReadOrDefault(StoragePaths.OverridesFile, static () => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
        string defaultTarget = ResolveStandardLaunchTarget(game);
        string chosenTarget = defaultTarget;
        bool usedAlt = false;

        if (!IsGameProcessAliveFast(game.ExePath) &&
            overrides.TryGetValue(game.Name, out string? altPath) &&
            !string.IsNullOrWhiteSpace(altPath) &&
            File.Exists(altPath))
        {
            string? picked = ShowSteamStyleLaunchPicker(app, game, defaultTarget, altPath);
            if (picked is null)
                return;
            chosenTarget = picked;
            usedAlt = string.Equals(picked, altPath, StringComparison.OrdinalIgnoreCase);
        }

        app.Settings.LastGameExePath = game.ExePath;
        JsonStore.WriteAtomic(StoragePaths.ConfigFile, app.Settings);
        SessionLaunchFlow.LaunchAndWatch(app, game, chosenTarget, false, usedAlt);
    }

    // Подбирает лаунчер перед запуском игры по аналогии с v0.1.9.2 (Steam / Epic URI и HoYoPlay launcher.exe).
    private static string ResolveStandardLaunchTarget(InstalledGameEntry game)
    {
        if (!string.IsNullOrWhiteSpace(game.LaunchUri))
            return game.LaunchUri;

        bool isHoyo = game.Source.Contains("HoYo", StringComparison.OrdinalIgnoreCase)
            || game.Name.Contains("Genshin", StringComparison.OrdinalIgnoreCase)
            || game.Name.Contains("Honkai", StringComparison.OrdinalIgnoreCase)
            || game.Name.Contains("Star Rail", StringComparison.OrdinalIgnoreCase)
            || game.Name.Contains("Zenless Zone Zero", StringComparison.OrdinalIgnoreCase);

        if (isHoyo)
        {
            string? hyp = FindHoYoPlayLauncherExe();
            if (!string.IsNullOrWhiteSpace(hyp))
                return hyp;
        }

        return game.ExePath;
    }

    private static string? FindHoYoPlayLauncherExe()
    {
        foreach (var root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            foreach (string sub in new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            })
            {
                try
                {
                    using var rk = root.OpenSubKey(sub);
                    if (rk is null) continue;
                    foreach (string name in rk.GetSubKeyNames())
                    {
                        if (!name.StartsWith("HYP", StringComparison.OrdinalIgnoreCase)) continue;
                        using var item = rk.OpenSubKey(name);
                        string? loc = item?.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrWhiteSpace(loc))
                        {
                            string candidate = Path.Combine(loc, "launcher.exe");
                            if (File.Exists(candidate)) return candidate;
                        }
                    }
                }
                catch { }
            }
        }

        const string fallback = @"C:\Program Files\HoYoPlay\launcher.exe";
        return File.Exists(fallback) ? fallback : null;
    }

    private static string? ShowSteamStyleLaunchPicker(App app, InstalledGameEntry game, string standardTarget, string altTarget)
    {
        bool isEn = string.Equals(app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase);
        string? result = null;
        Window dlg = new()
        {
            Title = game.Name,
            Width = 430,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Owner = app.MainWindow
        };
        dlg.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushWindowBg");

        StackPanel body = new() { Margin = new Thickness(20) };
        TextBlock hdr = new()
        {
            Text = isEn ? $"Choose launch option for {game.Name}" : $"Выберите вариант запуска: {game.Name}",
            FontSize = 14.5,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        body.Children.Add(hdr);

        string stdLabel = !string.IsNullOrWhiteSpace(game.LaunchUri)
            ? (isEn ? $"Play via {game.Source}" : $"Запустить через {game.Source}")
            : (isEn ? $"Standard launch ({Path.GetFileName(standardTarget)})" : $"Стандартный запуск ({Path.GetFileName(standardTarget)})");

        Button stdBtn = new() { Content = stdLabel, Margin = new Thickness(0, 0, 0, 8), HorizontalContentAlignment = HorizontalAlignment.Left };
        stdBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
        stdBtn.Click += (_, _) => { result = standardTarget; dlg.DialogResult = true; dlg.Close(); };

        Button altBtn = new()
        {
            Content = isEn ? $"Alt. launch ({Path.GetFileName(altTarget)})" : $"Альт. запуск ({Path.GetFileName(altTarget)})",
            Margin = new Thickness(0, 0, 0, 10),
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        altBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        altBtn.Click += (_, _) => { result = altTarget; dlg.DialogResult = true; dlg.Close(); };

        Button cancelBtn = new() { Content = isEn ? "Cancel" : "Отмена", HorizontalAlignment = HorizontalAlignment.Right };
        cancelBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPillButton");
        cancelBtn.Click += (_, _) => { result = null; dlg.Close(); };

        body.Children.Add(stdBtn);
        body.Children.Add(altBtn);
        body.Children.Add(cancelBtn);
        dlg.Content = body;
        dlg.ShowDialog();
        return result;
    }

    // Вспомогательно включает перенос строк для длинных названий игр.
    private static TextBlock WithWrap(this TextBlock tb) { tb.TextWrapping = TextWrapping.Wrap; return tb; }
    // Создаёт карточку в цветах активной темы.
    private static Border MakeCard() { var b = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14), BorderThickness = new Thickness(1) }; b.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg"); b.SetResourceReference(Border.BorderBrushProperty, "BrushBorder"); return b; }
    // Перегрузка под порядок аргументов (isEn, app) из MainWindow.
    public static UIElement Build(bool isEn, App app) => Build(app, isEn);
    // Перегрузка под вызов HomeSectionView.Build(isEn) из MainWindow.
    public static UIElement Build(bool isEn) => Build((App)System.Windows.Application.Current, isEn);
    /* Кэшируем железо и экран на время работы программы и проверяем процессы только по имени. */
    private static PcSpecsSummary? _cachedSpecs;
    private static DisplaySyncStatus? _cachedDisp;
    private static bool IsGameProcessAliveFast(string exePath) { string key = Path.GetFileNameWithoutExtension(exePath); if (key.StartsWith("vconsole", StringComparison.OrdinalIgnoreCase)) key = "deadlock"; if (key.Length == 0) return false; var list = System.Diagnostics.Process.GetProcessesByName(key); bool alive = list.Length != 0; foreach (var pr in list) pr.Dispose();         
        return alive; }
    // Собирает цветные строки конфига ПК с реальной версией Windows 11/10 из реестра.
    private static void FillPcSpecRows(StackPanel host, string rawLine, bool isEn)
    {
        var parts = rawLine.Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries);
        using var rk = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        string prod = (rk?.GetValue("ProductName") as string ?? "Windows").Replace("Windows 10", Environment.OSVersion.Version.Build >= 22000 ? "Windows 11" : "Windows 10");
        string dispVer = rk?.GetValue("DisplayVersion") as string ?? "";
        string curBuild = rk?.GetValue("CurrentBuildNumber") as string ?? Environment.OSVersion.Version.Build.ToString();
        object? ubr = rk?.GetValue("UBR");
        string fullBuild = ubr is not null ? $"{curBuild}.{ubr}" : curBuild;
        string osText = $"{prod} {dispVer} ({(isEn ? "build" : "сборка")} {fullBuild})".Replace("  ", " ");
        var scr = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        string resText = scr is { } b ? $"{b.Width}x{b.Height}" : "—";
        (string Lbl, string Val)[] rows =
        [
            (isEn ? "GPU:" : "Видеокарта:", parts.Length > 0 ? parts[0] : "—"),
            (isEn ? "CPU:" : "Процессор:", parts.Length > 1 ? parts[1] : "—"),
            (isEn ? "RAM:" : "ОЗУ:", parts.Length > 2 ? parts[2] : "—"),
            (isEn ? "OS:" : "Система:", osText),
            (isEn ? "Display:" : "Экран:", resText + (parts.Length > 3 ? " · " + parts[3] : ""))
        ];
        foreach (var (lbl, val) in rows)
        {
            TextBlock row = new() { FontSize = 12, Margin = new Thickness(0, 0, 0, 3), TextWrapping = TextWrapping.Wrap };
            var r1 = new System.Windows.Documents.Run(lbl + " ");
            r1.SetResourceReference(System.Windows.Documents.Run.ForegroundProperty, "BrushTextMuted");
            var r2 = new System.Windows.Documents.Run(val);
            r2.SetResourceReference(System.Windows.Documents.Run.ForegroundProperty, "BrushTextPrimary");
            row.Inlines.Add(r1);
            row.Inlines.Add(r2);
            host.Children.Add(row);
        }
    }
}
