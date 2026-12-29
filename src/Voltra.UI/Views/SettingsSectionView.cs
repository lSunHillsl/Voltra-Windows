using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Voltra.Core;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using CheckBox = System.Windows.Controls.CheckBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;

namespace Voltra.UI.Views;

public static class SettingsSectionView
{
    private static readonly string[] ThemeNames = ["Dark Cyan", "Dark Emerald", "AMOLED", "Light Clean", "Custom"];
    private static readonly string[] SwatchHex = ["#38D9F5", "#2ED6A1", "#E6EDF5", "#0987F5", "#9B87F5"];
    private static readonly string[] CustomBgs = ["#090D12", "#0D1F1B", "#171326", "#EEF2F6"];
    private static readonly string[] CustomAccs = ["#38D9F5", "#2ED6A1", "#F5C451", "#9B87F5", "#F9738F", "#60A5FA"];

    public static Border Build(VoltraSettings settings, bool isEn, Action markDraftDirty, Action applyAppearance, Action switchLanguage)
    {
        StackPanel outer = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
        Grid topGrid = new();
        topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
        topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14, GridUnitType.Pixel) });
        topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        StackPanel left = new();
        StackPanel right = new();

        TextBlock Lbl(string ru, string en)
        {
            TextBlock tb = new() { Text = isEn ? en : ru, Width = 142, VerticalAlignment = VerticalAlignment.Center };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            return tb;
        }

        bool IsCustom() =>
            string.Equals(settings.ThemeName, "Custom", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(settings.ThemeName, "Своя (Custom)", StringComparison.OrdinalIgnoreCase);

        StackPanel customBar = new() { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 8), Visibility = IsCustom() ? Visibility.Visible : Visibility.Collapsed };

        void SaveCustom(string? bgHex, string? accHex)
        {
            ThemePalette cur = ThemeCatalog.Resolve("Custom", settings.WindowOpacityPercent);
            if (bgHex is not null)
            {
                cur.WindowBackgroundHex = bgHex;
                bool light = bgHex == "#EEF2F6";
                cur.SurfaceHex = bgHex switch { "#EEF2F6" => "#FFFFFF", "#0D1F1B" => "#132B26", "#171326" => "#211B36", _ => "#121A23" }; cur.SidebarHex = bgHex switch { "#EEF2F6" => "#E2E8F0", "#0D1F1B" => "#091613", "#171326" => "#110E1D", _ => "#070A0E" };
                cur.TextPrimaryHex = light ? "#18222C" : "#E6EDF3";
                cur.TextMutedHex = light ? "#5A6572" : "#8A94A0";
                cur.BorderHex = light ? "#CBD5E1" : "#263646";
            }
            if (accHex is not null) cur.AccentHex = accHex;
            ThemeCatalog.SaveCustom(cur);
            settings.ThemeName = "Custom";
            applyAppearance();
            markDraftDirty();
        }

        StackPanel bgRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        bgRow.Children.Add(Lbl("Фон окна:", "Window bg:"));
        foreach (string h in CustomBgs)
        {
            string pick = h;
            Border sw = new() { Width = 18, Height = 18, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pick)), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand };
            sw.MouseLeftButtonDown += (_, _) => SaveCustom(pick, null);
            bgRow.Children.Add(sw);
        }

        StackPanel accRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
        accRow.Children.Add(Lbl("Акцент и кнопки:", "Accent:"));
        foreach (string h in CustomAccs)
        {
            string pick = h;
            Border sw = new() { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pick)), Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand };
            sw.MouseLeftButtonDown += (_, _) => SaveCustom(null, pick);
            accRow.Children.Add(sw);
        }

        Button dlgBtn = new() { Content = "...", Width = 28, Height = 24, Padding = new Thickness(0), ToolTip = isEn ? "Custom accent color" : "Свой цвет акцента" };
        dlgBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        dlgBtn.Click += (_, _) =>
        {
            using var cd = new System.Windows.Forms.ColorDialog();
            if (cd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                SaveCustom(null, $"#{cd.Color.R:X2}{cd.Color.G:X2}{cd.Color.B:X2}");
        };
        accRow.Children.Add(dlgBtn);
        customBar.Children.Add(bgRow);
        customBar.Children.Add(accRow);

        TextBlock themeNote = new() { FontSize = 11, Margin = new Thickness(142, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
        themeNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        void SyncThemeNote()
        {
            bool c = IsCustom();
            themeNote.Text = (isEn ? "Active: " : "Активна: ") + (c ? (isEn ? "Custom" : "Своя (Custom)") : settings.ThemeName) + (isEn ? " · 5th = Custom" : " · 5-я = Своя (Custom)");
            customBar.Visibility = c ? Visibility.Visible : Visibility.Collapsed;
        }

        StackPanel themeRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        themeRow.Children.Add(Lbl("Тема:", "Theme:"));
        for (int i = 0; i < ThemeNames.Length; i++)
        {
            int k = i;
            /* Берём реальные фон и акцент темы напрямую из ThemeCatalog.Resolve. */ ThemePalette tp = ThemeCatalog.Resolve(ThemeNames[k], 100); Border dot = new() { Width = 18, Height = 18, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1.5), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ThemeNames[k] == "Dark Cyan" ? "#102B3D" : ThemeNames[k] == "AMOLED" ? "#000000" : tp.WindowBackgroundHex)), BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(tp.AccentHex)), Child = ThemeNames[k] == "Custom" ? new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = new LinearGradientBrush(new GradientStopCollection { new((Color)ColorConverter.ConvertFromString("#38D9F5"), 0), new((Color)ColorConverter.ConvertFromString("#9B87F5"), 0.5), new((Color)ColorConverter.ConvertFromString("#F9738F"), 1) }, 45) } : new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(tp.AccentHex)) } };
            Button sw = new() { Content = dot, Width = 34, Height = 26, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0), ToolTip = ThemeNames[k] == "Custom" ? (isEn ? "Custom" : "Своя (Custom)") : ThemeNames[k] };
            sw.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            sw.Click += (_, _) => { settings.ThemeName = ThemeNames[k]; SyncThemeNote(); applyAppearance(); markDraftDirty(); };
            themeRow.Children.Add(sw);
        }

        SyncThemeNote();
        left.Children.Add(themeRow);
        left.Children.Add(themeNote);
        left.Children.Add(customBar);
        StackPanel opRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        opRow.Children.Add(Lbl("Прозрачность:", "Opacity:"));
        Slider opSl = new()
        {
            Minimum = ThemeCatalog.MinOpacityPercent,
            Maximum = ThemeCatalog.MaxOpacityPercent,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            Width = 160,
            Value = Math.Clamp(settings.WindowOpacityPercent, ThemeCatalog.MinOpacityPercent, ThemeCatalog.MaxOpacityPercent)
        };
        TextBlock opVal = new() { Text = $"{(int)opSl.Value}%", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        opVal.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        opSl.ValueChanged += (_, e) =>
        {
            int pct = Math.Clamp((int)Math.Round(e.NewValue), ThemeCatalog.MinOpacityPercent, ThemeCatalog.MaxOpacityPercent);
            settings.WindowOpacityPercent = pct;
            opVal.Text = $"{pct}%";
            applyAppearance();
            markDraftDirty();
        };
        opRow.Children.Add(opSl);
        opRow.Children.Add(opVal);
        left.Children.Add(opRow);

        StackPanel langRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
        langRow.Children.Add(Lbl("Язык:", "Language:"));
        ComboBox langBox = new() { Width = 92 };
        langBox.Items.Add("RU");
        langBox.Items.Add("EN");
        langBox.SelectedIndex = isEn ? 1 : 0;
        langBox.SelectionChanged += (_, _) => { settings.Language = langBox.SelectedIndex == 1 ? "en" : "ru"; switchLanguage(); markDraftDirty(); };
        langRow.Children.Add(langBox);
        left.Children.Add(langRow);

        CheckBox? sumToggle = null;
        TextBlock fpsNote = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) };
        fpsNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        void SyncFpsDep()
        {
            bool on = settings.CollectExternalFpsLogs;
            if (sumToggle is not null) { sumToggle.IsEnabled = on; sumToggle.Opacity = on ? 1.0 : 0.45; }
            fpsNote.Opacity = on ? 1.0 : 0.45;
            fpsNote.Text = on
                ? (isEn ? "Session summary is available after rollback." : "Локальные логи FPS сохраняются в выбранной папке.")
                : (isEn ? "Session summary is locked while FPS log reader is off." : "Чтение локальных логов FPS выключено.");
        }

        CheckBox Tog(string ru, string en, bool val, Action<bool> set)
        {
            DockPanel row = new() { Margin = new Thickness(0, 0, 0, 8), MaxWidth = 360, HorizontalAlignment = HorizontalAlignment.Left };
            CheckBox cb = new() { IsChecked = val, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            cb.SetResourceReference(FrameworkElement.StyleProperty, "VoltraToggle");
            cb.Checked += (_, _) => { set(true); markDraftDirty(); };
            cb.Unchecked += (_, _) => { set(false); markDraftDirty(); };
            DockPanel.SetDock(cb, Dock.Right);
            row.Children.Add(cb);
            TextBlock tb = new() { Text = isEn ? en : ru, Width = 280, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            row.Children.Add(tb);
            right.Children.Add(row);
            return cb;
        }

        Tog("Запуск с Windows в трей", "Start with Windows in tray", settings.AutoStartWithWindows, v => { settings.AutoStartWithWindows = v; AutoStartManager.Sync(v); });
        Tog("Проверять обновления при старте", "Check updates on startup", settings.CheckUpdatesOnStartup, v => settings.CheckUpdatesOnStartup = v);
        Tog("Скачивать обновления в фоне", "Download updates in background", settings.DownloadUpdatesInBackground, v => settings.DownloadUpdatesInBackground = v);
        Tog("Анимации и плавные переходы", "UI animations and transitions", settings.UiAnimationsEnabled, v => settings.UiAnimationsEnabled = v);
        bool suppressFpsToggle = false;
        CheckBox? fpsToggle = null;
        fpsToggle = Tog("Подхватывать логи FPS при выходе", "Read FPS logs on exit", settings.CollectExternalFpsLogs, v =>
        {
            if (suppressFpsToggle)
                return;
            if (v && !settings.CollectExternalFpsLogs)
            {
                string msg = isEn
                    ? "Voltra will read only local FPS logs on game exit (CapFrameX, PresentMon, RTSS, Fraps). Nothing is sent over the network. Enable?"
                    : "Voltra будет читать только локальные логи FPS после выхода из игры (CapFrameX, PresentMon, RTSS, Fraps). В сеть ничего не отправляется. Включить?";
                string cap = isEn ? "FPS log reader" : "Сборщик логов FPS";
                if (System.Windows.MessageBox.Show(msg, cap, MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
                {
                    settings.CollectExternalFpsLogs = false;
                    settings.ShowSessionSummaryCard = false;
                    if (fpsToggle is not null)
                    {
                        suppressFpsToggle = true;
                        fpsToggle.Dispatcher.BeginInvoke(() =>
                        {
                            fpsToggle.IsChecked = false;
                            suppressFpsToggle = false;
                        });
                    }
                    SyncFpsDep();
                    return;
                }
            }
            settings.CollectExternalFpsLogs = v;
            if (!v) settings.ShowSessionSummaryCard = false;
            SyncFpsDep();
        });
        sumToggle = null;
        right.Children.Add(fpsNote);
        SyncFpsDep();

        Border MakeCard(string ru, string en, UIElement body, Thickness pad)
        {
            string cardIconFile = ru.Contains("Оформление") ? "nav_palette.png" : ru.Contains("Поведение") ? "nav_sliders.png" : "nav_folder_filled.png";
            StackPanel sp = new();
            TextBlock hdr = new() { Text = isEn ? en : ru, FontSize = 15.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
            hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
            StackPanel cardHdrRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) }; cardHdrRow.Children.Add(UiIcons.Tinted(cardIconFile, 14, "BrushAccent", new Thickness(0, 0, 7, 0))); hdr.Margin = new Thickness(0); cardHdrRow.Children.Add(hdr); sp.Children.Add(cardHdrRow); sp.Children.Add(body);
            Border b = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = pad, Child = sp };
            b.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
            b.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            return b;
        }

        Border leftCard = MakeCard("Оформление и язык", "Appearance & language", left, new Thickness(18));
        Border rightCard = MakeCard("Поведение и логи", "Behavior & logs", right, new Thickness(18));
        Grid.SetColumn(leftCard, 0);
        Grid.SetColumn(rightCard, 2);
        topGrid.Children.Add(leftCard);
        topGrid.Children.Add(rightCard);
        outer.Children.Add(topGrid);

        WrapPanel dirRow = new() { Margin = new Thickness(0) };
        Button FolderBtn(string cap, bool isMods, string tip)
        {
            StackPanel sp = new() { Orientation = Orientation.Horizontal };
            sp.Children.Add(UiIcons.Tinted("nav_folder.png", 14, "BrushTextPrimary", new Thickness(0, 0, 6, 0)));
            sp.Children.Add(new TextBlock { Text = cap, VerticalAlignment = VerticalAlignment.Center });
            Button b = new() { Content = sp, Margin = new Thickness(0, 0, 8, 6), ToolTip = tip };
            b.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            b.Click += (_, _) => Process.Start("explorer.exe", StoragePaths.ConnectUserDataFolder(null, isMods));
            return b;
        }

        dirRow.Children.Add(FolderBtn("Logs", false, isEn ? @"Documents\Voltra\Logs" : @"Документы\Voltra\Logs"));
        dirRow.Children.Add(FolderBtn("Mods", true, isEn ? @"Documents\Voltra\Mods" : @"Документы\Voltra\Mods"));

        TextBlock updNote = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 6) };
        updNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        Button updBtn = new() { Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { UiIcons.Tinted("nav_updates.png", 13, "BrushTextPrimary", new Thickness(0, 0, 6, 0)), new TextBlock { Text = isEn ? "Check updates" : "Проверить версию", VerticalAlignment = VerticalAlignment.Center } } }, Margin = new Thickness(0, 0, 8, 6) };
        updBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        updBtn.Click += async (_, _) => { if (System.Windows.Window.GetWindow(updBtn) is System.Windows.Window ow) await AppUpdater.PromptAndApplyAsync(ow, isEn, manual: true); };

        Button guideBtn = new() { Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { UiIcons.Tinted("nav_help.png", 13, "BrushTextPrimary", new Thickness(0, 0, 6, 0)), new TextBlock { Text = isEn ? "Guide" : "Справка", VerticalAlignment = VerticalAlignment.Center } } }, Margin = new Thickness(0, 0, 8, 6) };
        guideBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        guideBtn.Click += (_, _) => new GuideWindow(ThemeCatalog.Resolve(settings.ThemeName, settings.WindowOpacityPercent), isEn) { Owner = Window.GetWindow(guideBtn) }.ShowDialog();

        dirRow.Children.Add(updBtn);
        dirRow.Children.Add(guideBtn);
        dirRow.Children.Add(updNote);

        Border toolsCard = MakeCard("Папки и обновления", "Folders & updates", dirRow, new Thickness(18, 14, 18, 12));
        toolsCard.Margin = new Thickness(0, 12, 0, 0);
        outer.Children.Add(toolsCard);
        return new Border { Child = outer };
    }
}
