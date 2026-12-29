using Control = System.Windows.Controls.Control;
using CheckBox = System.Windows.Controls.CheckBox;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Voltra.Core;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
namespace Voltra.UI;
public sealed class FirstRunWindow : Window
{
    // Безрамочное окно первичной настройки при первом запуске Voltra.
    public FirstRunWindow(App app)
    {
        var s = app.Settings;
        bool en = string.Equals(s.Language, "en", StringComparison.OrdinalIgnoreCase);
        Width = 460; Height = 360; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; BorderThickness = new Thickness(1);
        SetResourceReference(BackgroundProperty, "BrushSurfaceBg");
        SetResourceReference(BorderBrushProperty, "BrushBorder");
        MouseLeftButtonDown += (_, ev) => { if (ev.LeftButton == MouseButtonState.Pressed) DragMove(); };

        var root = new StackPanel { Margin = new Thickness(22) };
        var hdr = new TextBlock { Text = en ? "Voltra — Quick setup" : "Voltra — Первичная настройка", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) };
        hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent"); root.Children.Add(hdr);
        var langBox = new ComboBox { Margin = new Thickness(0, 0, 0, 10) };
        langBox.Items.Add("ru"); langBox.Items.Add("en"); langBox.SelectedItem = en ? "en" : "ru"; root.Children.Add(langBox);
        var themeBox = new ComboBox { Margin = new Thickness(0, 0, 0, 12) };
        foreach (string th in new[] { "Dark Cyan", "Dark Emerald", "AMOLED", "Light Clean", "Custom" }) themeBox.Items.Add(th);
        themeBox.SelectedItem = string.IsNullOrWhiteSpace(s.ThemeName) ? "Dark Cyan" : s.ThemeName; root.Children.Add(themeBox);
        var autoChk = new CheckBox { Content = en ? "Auto-attach launched games" : "Автоперехват запущенных игр", IsChecked = s.AutoAttachExternalGames, Margin = new Thickness(0, 0, 0, 10) };
        autoChk.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary"); root.Children.Add(autoChk);
        var fpsChk = new CheckBox { Content = en ? "Read FPS logs on exit (CapFrameX, PresentMon, RTSS, Fraps)" : "Подхватывать логи FPS при выходе (CapFrameX, PresentMon, RTSS, Fraps)", IsChecked = s.CollectExternalFpsLogs };
        fpsChk.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary"); root.Children.Add(fpsChk);
        var depNote = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 14) };
        depNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        void SyncDep() { bool on = fpsChk.IsChecked == true; depNote.Opacity = on ? 1.0 : 0.45; depNote.Text = on ? (en ? "Session summary card is available after rollback." : "Сводка итогов сессии доступна после экрана отката.") : (en ? "Session summary is locked while FPS log reader is off." : "Сводка итогов сессии заблокирована, пока выключен сборщик логов FPS."); }
        SyncDep(); fpsChk.Checked += (_, _) => SyncDep(); fpsChk.Unchecked += (_, _) => SyncDep(); root.Children.Add(depNote);
        var doneBtn = new Button { Content = en ? "Start Voltra" : "Начать работу", HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(14, 6, 14, 6), BorderThickness = new Thickness(1) };
        doneBtn.SetResourceReference(Control.ForegroundProperty, "BrushAccent"); doneBtn.SetResourceReference(Control.BorderBrushProperty, "BrushAccent"); doneBtn.Background = Brushes.Transparent;
        doneBtn.Click += (_, _) => { s.Language = langBox.SelectedItem?.ToString() ?? "ru"; s.ThemeName = themeBox.SelectedItem?.ToString() ?? "Dark Cyan"; s.AutoAttachExternalGames = autoChk.IsChecked == true; s.CollectExternalFpsLogs = fpsChk.IsChecked == true; if (!s.CollectExternalFpsLogs) s.ShowSessionSummaryCard = false; s.FirstRunCompleted = true; JsonStore.WriteAtomic(StoragePaths.ConfigFile, s); Close(); };
        root.Children.Add(doneBtn); Content = root;
    }
}