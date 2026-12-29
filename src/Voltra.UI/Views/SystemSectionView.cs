using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Voltra.Core;

namespace Voltra.UI.Views;

public static class SystemSectionView
{
    public static StackPanel Build(VoltraSettings settings, bool isEn, Action markDraftDirty)
    {
        StackPanel root = new();
        StackPanel mtStack = new();

        TextBlock mtTitle = new()
        {
            Text = isEn ? "Multitasking & background apps" : "Многозадачность и фоновые программы",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0)
        };
        mtTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");

        StackPanel mtTitleIconRow = new()
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 6)
        };
        mtTitleIconRow.Children.Add(UiIcons.Tinted("nav_layers.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0)));
        mtTitleIconRow.Children.Add(mtTitle);
        mtStack.Children.Add(mtTitleIconRow);

        StackPanel controls = new()
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 10, 0, 8)
        };
        System.Windows.Controls.ComboBox presetBox = new() { Width = 200, Margin = new Thickness(0, 0, 8, 0) };
        presetBox.Items.Add(isEn ? "Game only" : "Только игра");
        presetBox.Items.Add(isEn ? "Game + voice" : "Игра + связь");
        presetBox.Items.Add(isEn ? "Work / stream" : "Стрим / работа");
        presetBox.Items.Add(isEn ? "Custom" : "Пользовательский");
        presetBox.SelectedIndex = 1;
        int lastBasePreset = 1;

        System.Windows.Controls.Button refreshBtn = new()
        {
            Content = UiIcons.Tinted("nav_refresh.png", 14, "BrushTextPrimary"),
            Width = 34,
            Padding = new Thickness(4),
            Margin = new Thickness(0, 0, 8, 0),
            ToolTip = isEn ? "Refresh running apps" : "Обновить список запущенных программ"
        };
        System.Windows.Controls.Button browseBtn = new()
        {
            Content = isEn ? "Browse..." : "Обзор...",
            Padding = new Thickness(12, 5, 12, 5)
        };
        controls.Children.Add(presetBox);
        controls.Children.Add(refreshBtn);
        controls.Children.Add(browseBtn);
        mtStack.Children.Add(controls);

        TextBlock presetHint = new() { FontSize = 12, Margin = new Thickness(0, 0, 0, 8) };
        presetHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        string PresetHint(int idx) => idx switch
        {
            0 => isEn ? "Keeps only system and VPN/DPI tunnels." : "Остаются только система и VPN / DPI-туннели.",
            2 => isEn ? "Keeps voice, browsers, OBS and code editors." : "Остаются связь, браузеры, OBS и редакторы.",
            3 => isEn ? "Uses your personal rules across both columns." : "Работают ваши личные правила между двумя колонками.",
            _ => isEn ? "Keeps Discord, Telegram and TeamSpeak." : "Остаются Discord, Telegram и TeamSpeak."
        };
        presetHint.Text = PresetHint(presetBox.SelectedIndex);
        presetBox.SelectionChanged += (_, _) => presetHint.Text = PresetHint(presetBox.SelectedIndex);
        mtStack.Children.Add(presetHint);

        Grid columnsGrid = new();
        columnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46, GridUnitType.Pixel) });
        columnsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        System.Windows.Controls.ListBox MakeListBox()
        {
            System.Windows.Controls.ListBox lb = new()
            {
                BorderThickness = new Thickness(1),
                SelectionMode = System.Windows.Controls.SelectionMode.Extended,
                MinHeight = 110
            };
            lb.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushSurfaceAlt");
            lb.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "BrushTextPrimary");
            lb.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrushBorder");
            return lb;
        }

        System.Windows.Controls.ListBox activeList = MakeListBox();
        System.Windows.Controls.ListBox throttleList = MakeListBox();
        StackPanel leftCol = new();
        TextBlock leftHdr = new()
        {
            Text = isEn ? "Active in game" : "Оставлять активными",
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        };
        leftHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        leftCol.Children.Add(leftHdr);
        leftCol.Children.Add(activeList);

        StackPanel rightCol = new();
        TextBlock rightHdr = new()
        {
            Text = isEn ? "Throttle in game" : "Приглушать в игре",
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        };
        rightHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        rightCol.Children.Add(rightHdr);
        rightCol.Children.Add(throttleList);

        StackPanel moveCol = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(4, 18, 4, 0)
        };
        System.Windows.Controls.Button toThrottleBtn = new()
        {
            Content = "→",
            MinWidth = 0,
            Width = 34,
            Height = 30,
            Padding = new Thickness(0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalContentAlignment = System.Windows.VerticalAlignment.Center,
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 6),
            ToolTip = isEn ? "Move selected to Throttle (Ctrl/Shift)" : "Перенести выделенные в «Приглушать» (Ctrl / Shift)"
        };
        toThrottleBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        System.Windows.Controls.Button toActiveBtn = new()
        {
            Content = "←",
            MinWidth = 0,
            Width = 34,
            Height = 30,
            Padding = new Thickness(0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalContentAlignment = System.Windows.VerticalAlignment.Center,
            FontSize = 14,
            ToolTip = isEn ? "Move selected to Active (Ctrl/Shift)" : "Перенести выделенные в «Активные» (Ctrl / Shift)"
        };
        toActiveBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
        moveCol.Children.Add(toThrottleBtn);
        moveCol.Children.Add(toActiveBtn);

        Grid.SetColumn(leftCol, 0);
        Grid.SetColumn(moveCol, 1);
        Grid.SetColumn(rightCol, 2);
        columnsGrid.Children.Add(leftCol);
        columnsGrid.Children.Add(moveCol);
        columnsGrid.Children.Add(rightCol);

        List<BackgroundAppEntry> activeRows = [];
        List<BackgroundAppEntry> throttleRows = [];
        TextBlock customStatus = new() { FontSize = 11.5, Margin = new Thickness(0, 5, 0, 0) };
        customStatus.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        void ReloadApps()
        {
            MultitaskingPreset preset = presetBox.SelectedIndex switch
            {
                0 => MultitaskingPreset.GameOnly,
                2 => MultitaskingPreset.WorkAndStream,
                _ => MultitaskingPreset.GameAndVoice
            };
            activeList.Items.Clear();
            throttleList.Items.Clear();
            activeRows.Clear();
            throttleRows.Clear();

            foreach (BackgroundAppEntry row in MultitaskingPlanner.BuildLiveSnapshot(settings, preset))
            {
                if (row.Policy == BackgroundPolicy.Locked)
                {
                    if (!row.IsRunningNow) continue;
                    activeRows.Add(row);
                    string role = ProtectedApps.DescribeRole(row.ProcessName, isEn);
                    activeList.Items.Add(isEn ? $"{row.ProcessName}  ·  {role}" : $"{row.ProcessName}  ·  {role}");
                }
                else if (row.Policy == BackgroundPolicy.Allow)
                {
                    activeRows.Add(row);
                    activeList.Items.Add(row.ProcessName);
                }
                else
                {
                    throttleRows.Add(row);
                    throttleList.Items.Add(row.ProcessName);
                }
            }
        }

        void MoveSelected(System.Windows.Controls.ListBox srcList, List<BackgroundAppEntry> srcRows, bool allowTarget)
        {
            int[] indices = [.. srcList.SelectedItems.Cast<object>().Select(x => srcList.Items.IndexOf(x)).Where(i => i >= 0).Distinct().OrderBy(i => i)];
            if (indices.Length == 0)
            {
                customStatus.Text = isEn ? "Select one or more apps first (Ctrl/Shift works)." : "Сначала выделите одну или несколько строк (работает Ctrl / Shift).";
                return;
            }
            int moved = 0, skipped = 0;
            foreach (int i in indices)
            {
                if (i < 0 || i >= srcRows.Count) continue;
                BackgroundAppEntry item = srcRows[i];
                if (item.Policy == BackgroundPolicy.Locked) { skipped++; continue; }
                MultitaskingPlanner.AddOrUpdateCustomRule(settings, item.ProcessName, allowTarget);
                moved++;
            }
            if (moved > 0)
            {
                if (presetBox.SelectedIndex != 3) presetBox.SelectedIndex = 3;
                markDraftDirty();
                ReloadApps();
                customStatus.Text = allowTarget
                    ? (isEn ? $"Moved to Active: {moved}" : $"Перенесено в «Активные»: {moved}")
                    : (isEn ? $"Moved to Throttle: {moved}" : $"Перенесено в «Приглушать»: {moved}");
            }
            else if (skipped > 0)
            {
                customStatus.Text = isEn ? "Protected system, VPN and DPI processes cannot be moved." : "Защищённые процессы системы, VPN и DPI нельзя переносить.";
            }
        }

        presetBox.SelectionChanged += (_, _) => { if (presetBox.SelectedIndex is >= 0 and <= 2) { lastBasePreset = presetBox.SelectedIndex; settings.ProcessRules.Clear(); markDraftDirty(); if (presetBox.SelectedIndex == 3) presetBox.SelectedIndex = lastBasePreset; } ReloadApps(); };
        refreshBtn.Click += (_, _) =>
        {
            if (refreshBtn.Content is FrameworkElement refEl)
            {
                refEl.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                var rt = new System.Windows.Media.RotateTransform(0);
                refEl.RenderTransform = rt;
                rt.BeginAnimation(
                    System.Windows.Media.RotateTransform.AngleProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(360))
                );
            }
            settings.ProcessRules.Clear(); markDraftDirty(); if (presetBox.SelectedIndex == 3) presetBox.SelectedIndex = lastBasePreset;
            ReloadApps();
            customStatus.Text = isEn ? "Reset to selected preset." : "Сброшено к выбранному пресету.";
        };
        toThrottleBtn.Click += (_, _) => MoveSelected(activeList, activeRows, false);
        toActiveBtn.Click += (_, _) => MoveSelected(throttleList, throttleRows, true);
        activeList.MouseDoubleClick += (_, _) => MoveSelected(activeList, activeRows, false);
        throttleList.MouseDoubleClick += (_, _) => MoveSelected(throttleList, throttleRows, true);
        browseBtn.Click += (_, _) =>
        {
            Microsoft.Win32.OpenFileDialog dlg = new()
            {
                Filter = isEn ? "Programs (*.exe)|*.exe" : "Программы (*.exe)|*.exe",
                Title = isEn ? "Allow program alongside game" : "Выберите программу для работы рядом с игрой"
            };
            if (dlg.ShowDialog() != true) return;
            MultitaskingPlanner.AddOrUpdateCustomRule(settings, dlg.FileName, true);
            if (presetBox.SelectedIndex != 3) presetBox.SelectedIndex = 3;
            markDraftDirty();
            ReloadApps();
        };

        void SyncProcListHeight()
        {
            double hostH = 0;
            DependencyObject? cur = activeList;
            while (cur is not null)
            {
                cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
                if (cur is ScrollViewer sv && sv.ViewportHeight > 120) { hostH = sv.ViewportHeight; break; }
            }
            if (hostH <= 0)
            {
                var mw = System.Windows.Application.Current?.MainWindow;
                hostH = mw is not null && mw.ActualHeight > 0 ? mw.ActualHeight - 130 : SystemParameters.WorkArea.Height * 0.72;
            }
            double targetMax = Math.Max(110, Math.Floor(hostH - 360));
            ScrollViewer.SetVerticalScrollBarVisibility(activeList, ScrollBarVisibility.Auto);
            ScrollViewer.SetVerticalScrollBarVisibility(throttleList, ScrollBarVisibility.Auto);
            activeList.MaxHeight = targetMax;
            throttleList.MaxHeight = targetMax;
        }
        activeList.Loaded += (_, _) =>
        {
            SyncProcListHeight();
            if (System.Windows.Application.Current?.MainWindow is { } mwResize)
            {
                mwResize.SizeChanged += (_, _) => activeList.Dispatcher.BeginInvoke(SyncProcListHeight, System.Windows.Threading.DispatcherPriority.Loaded);
                mwResize.StateChanged += (_, _) => activeList.Dispatcher.BeginInvoke(SyncProcListHeight, System.Windows.Threading.DispatcherPriority.Loaded);
            }
        };

        string lastProcSig = "";
        System.Windows.Threading.DispatcherTimer liveProcTimer = new() { Interval = TimeSpan.FromMilliseconds(2500) };
        liveProcTimer.Tick += (_, _) =>
        {
            if (activeList.SelectedItems.Count > 0 || throttleList.SelectedItems.Count > 0) return;
            MultitaskingPreset curPreset = presetBox.SelectedIndex switch
            {
                0 => MultitaskingPreset.GameOnly,
                2 => MultitaskingPreset.WorkAndStream,
                _ => MultitaskingPreset.GameAndVoice
            };
            string sig = string.Join("|", MultitaskingPlanner.BuildLiveSnapshot(settings, curPreset).Select(x => $"{x.ProcessName}:{(int)x.Policy}:{x.IsRunningNow}"));
            if (!string.Equals(sig, lastProcSig, StringComparison.Ordinal))
            {
                lastProcSig = sig;
                ReloadApps();
            }
        };
        activeList.Loaded += (_, _) => liveProcTimer.Start();
        activeList.Unloaded += (_, _) => liveProcTimer.Stop();
        ReloadApps();
        mtStack.Children.Add(columnsGrid);
        TextBlock toggleHint = new()
        {
            Text = isEn ? "Double-click a row or select multiple with Ctrl/Shift and use → / ←" : "Двойной клик по строке или множественный выбор (Ctrl / Shift) + кнопки → / ←",
            FontSize = 11,
            Margin = new Thickness(0, 6, 0, 0)
        };
        toggleHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        mtStack.Children.Add(toggleHint);
        mtStack.Children.Add(customStatus);

        Border mtCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 8), Child = mtStack };
        mtCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        mtCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        root.Children.Add(mtCard);
        StackPanel cacheStack = new();
        TextBlock cacheTitle = new() { Text = isEn ? ShaderCacheGuard.TitleEn : ShaderCacheGuard.TitleRu, FontSize = 15, FontWeight = FontWeights.SemiBold };
        cacheTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        cacheStack.Children.Add(new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6), Children = { UiIcons.Tinted("nav_cache.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0)), cacheTitle } });

        StackPanel modeRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 8) };
        string[] modeCodes = ["Off", "Ask", "Auto"];
        string[] modeLabels = isEn ? ["Off", "Ask", "Auto"] : ["Выкл", "Спросить", "Авто"];
        System.Windows.Controls.Button[] modeButtons = new System.Windows.Controls.Button[3];
        for (int i = 0; i != 3; i++)
        {
            string code = modeCodes[i];
            System.Windows.Controls.Button btn = new() { Content = modeLabels[i], MinWidth = 86, Margin = new Thickness(0, 0, 6, 0) };
            btn.Click += (_, _) => { settings.ShaderCacheGuardMode = code; for (int k = 0; k != 3; k++) modeButtons[k].SetResourceReference(FrameworkElement.StyleProperty, string.Equals(settings.ShaderCacheGuardMode, modeCodes[k], StringComparison.OrdinalIgnoreCase) ? "VoltraPrimaryButton" : "VoltraPillButton"); markDraftDirty(); };
            modeButtons[i] = btn;
            modeRow.Children.Add(btn);
        }
        for (int k = 0; k != 3; k++) modeButtons[k].SetResourceReference(FrameworkElement.StyleProperty, string.Equals(settings.ShaderCacheGuardMode, modeCodes[k], StringComparison.OrdinalIgnoreCase) ? "VoltraPrimaryButton" : "VoltraPillButton");
        cacheStack.Children.Add(modeRow);

        StackPanel sliderRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
        Slider thresholdSlider = new() { Minimum = ShaderCacheGuard.MinThresholdGb, Maximum = ShaderCacheGuard.MaxThresholdGb, TickFrequency = ShaderCacheGuard.StepThresholdGb, IsSnapToTickEnabled = true, Width = 220, Value = ShaderCacheGuard.SnapThresholdGb(settings.ShaderCacheThresholdGb) };
        TextBlock thresholdLabel = new() { Text = isEn ? $"{(int)thresholdSlider.Value} GB" : $"{(int)thresholdSlider.Value} ГБ", Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        thresholdLabel.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        thresholdSlider.ValueChanged += (_, e) => { int snapped = ShaderCacheGuard.SnapThresholdGb((int)Math.Round(e.NewValue)); settings.ShaderCacheThresholdGb = snapped; thresholdLabel.Text = isEn ? $"{snapped} GB" : $"{snapped} ГБ"; markDraftDirty(); };
        sliderRow.Children.Add(thresholdSlider);
        sliderRow.Children.Add(thresholdLabel);
        cacheStack.Children.Add(sliderRow);

        TextBlock cacheNote = new() { Text = isEn ? "Temporary driver shader files (10 GB recommended; cleans only files older than 3 days)." : "Временные файлы шейдеров драйвера (оптимально 10 ГБ; удаляются только файлы старше 3 дней).", FontSize = 12, TextWrapping = TextWrapping.Wrap };
        cacheNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        cacheStack.Children.Add(cacheNote);

        Border cacheCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 10), Child = cacheStack };
        cacheCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        cacheCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        root.Children.Add(cacheCard);

        StackPanel sysHelpStack = new();
        TextBlock sysHelpTitle = new() { Text = isEn ? "Guide" : "Справка", FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0) };
        sysHelpTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        StackPanel sysHelpRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 6) };
        sysHelpRow.Children.Add(UiIcons.Tinted("nav_help.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0)));
        sysHelpRow.Children.Add(sysHelpTitle);
        sysHelpStack.Children.Add(sysHelpRow);

                string BuildSysHelpText(int modeIdx) => modeIdx switch
        {
            0 => isEn
                ? "• Mode: Only game — maximum focus on the game process.\n• Left column keeps system services, VPN and DPI tunnels untouched.\n• Right column apps are throttled (lower priority, without closing windows) and restored automatically after exit."
                : "• Режим «Только игра»: максимум ресурсов отдаётся игре.\n• В левой колонке остаются система, VPN и DPI-туннели (не затрагиваются).\n• Программы из правой колонки приглушаются без закрытия окон и возвращаются в обычный режим после выхода из игры.",
            1 => isEn
                ? "• Mode: Game + voice — keeps voice chat (Discord, Telegram, TeamSpeak) in the active column alongside the game.\n• Protected system, VPN and DPI tunnels stay untouched.\n• Extra background apps in the right column are throttled without closing and restored automatically on game exit."
                : "• Режим «Игра + связь»: голосовые и чаты (Discord, Telegram, TeamSpeak) остаются в левой колонке рядом с игрой.\n• Защищённые процессы (система, VPN и DPI-туннели) не затрагиваются.\n• Лишние фоновые программы из правой колонки приглушаются без закрытия и восстанавливаются после выхода из игры.",
            2 => isEn
                ? "• Mode: Work / stream — keeps voice apps, browsers, OBS, and editors active during play.\n• Protected system, VPN and DPI tunnels stay untouched.\n• Unlisted background tasks in the right column are throttled gently and restored automatically when you exit the game."
                : "• Режим «Стрим / работа»: связь, браузеры, OBS и редакторы сохраняют обычный приоритет во время игры.\n• Защищённые процессы (система, VPN и DPI-туннели) не затрагиваются.\n• Остальные фоновые задачи из правой колонки мягко приглушаются и возвращаются к норме после выхода из игры.",
            _ => isEn
                ? "• Mode: Custom — uses your personal rules across both columns.\n• Double-click any unlocked row, or select multiple rows with Ctrl/Shift and move them with → / ←.\n• Click Browse... to add an .exe directly to Active; protected system, VPN, and DPI processes cannot be moved."
                : "• Режим «Пользовательский»: работают ваши личные правила между двумя колонками.\n• Дважды щёлкните по любой незащищённой строке или выделите несколько через Ctrl / Shift и перенесите кнопками → / ←.\n• Кнопка «Обзор...» добавляет выбранный .exe сразу в «Активные»; система, VPN и DPI-туннели защищены от переноса."
        };
        TextBlock sysHelpBody = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, LineHeight = 15.5, Text = BuildSysHelpText(presetBox.SelectedIndex) };
        sysHelpBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        presetBox.SelectionChanged += (_, _) => sysHelpBody.Text = BuildSysHelpText(presetBox.SelectedIndex);
        sysHelpStack.Children.Add(sysHelpBody);

        TextBlock cacheHelpBody = new()
        {
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 15.5,
            Margin = new Thickness(0, 8, 0, 0),
            Text = isEn
                ? "Shader cache guard:\n• Driver shader cache stores compiled game shaders; after driver updates old files pile up and can cause stutters.\n• 10 GB is a balanced default threshold (adjustable from 4 to 30 GB in 2 GB steps).\n• Off disables checks, Ask notifies before cleanup, and Auto removes only files older than 3 days down to 85% of the limit."
                : "Кэш шейдеров видеодрайвера:\n• В кэше хранятся заранее собранные шейдеры игр; после обновлений драйвера старые файлы копятся и могут давать подтормаживания.\n• По умолчанию выбран порог 10 ГБ (можно менять от 4 до 30 ГБ с шагом 2 ГБ).\n• «Выкл» отключает проверку, «Спросить» предупреждает перед очисткой, а «Авто» удаляет только файлы старше 3 дней до 85% от порога."
        };
        cacheHelpBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        sysHelpStack.Children.Add(cacheHelpBody);

        Border sysHelpCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 8, 0, 0), Child = sysHelpStack };
        sysHelpCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        sysHelpCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        root.Children.Add(sysHelpCard);
        return root;
    }
}
