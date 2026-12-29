using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Voltra.Core;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;

namespace Voltra.UI;

public sealed class ChangelogWindow : Window
{
    // Берём цвет из текущей палитры или подставляем запасной оттенок.
    public ChangelogWindow(ThemePalette palette, bool english)
    {
        Title = english ? "Voltra v0.2.0 — Changes" : "Voltra v0.2.0 — Изменения";
        Width = 480; Height = 360; ResizeMode = ResizeMode.NoResize; WindowStyle = WindowStyle.None; BorderThickness = new Thickness(1); MouseLeftButtonDown += (_, ev) => { if (ev.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove(); }; KeyDown += (_, ke) => { if (ke.Key == System.Windows.Input.Key.Escape) Close(); }; /* Закрытие окна по Escape. */ /* Безрамочное окно с перетаскиванием мышью. */ WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = BrushOf(palette, "#0D1318", "WindowBg", "WindowBackground", "Background");
        Foreground = BrushOf(palette, "#E8EEF2", "TextPrimary", "Text", "Foreground");
        var accent = BrushOf(palette, "#38BDF8", "Accent", "AccentColor", "AccentHex");
        var card = BrushOf(palette, "#141B22", "CardBg", "CardBackground", "Surface");
        var muted = BrushOf(palette, "#9AA0A6", "TextMuted", "MutedText", "TextSecondary");
        string[] items = english
            ? new[] { "• Native desktop window with tray icon and RU / EN switch.", "• Five themes, custom window/accent colors and 75–100% opacity.", "• Automatic session attach, favorites bar and safe rollback.", "• FPS log import from CapFrameX, PresentMon, Afterburner/RTSS and Fraps.", "• Session summary card with PNG copy and file save.", "• Shader Cache Guard (4–30 GB) and multitasking presets." }
            : new[] { "• Нативное окно с иконкой в трее и переключением RU / EN.", "• Пять тем оформления, свой цвет фона/акцента и прозрачность 75–100%.", "• Автоперехват запущенной игры, Избранное и безопасный откат.", "• Подхват логов FPS из CapFrameX, PresentMon, Afterburner/RTSS и Fraps.", "• Карточка итогов сессии с копированием и сохранением в PNG.", "• Контроль кэша шейдеров (4–30 ГБ) и пресеты многозадачности." };
        var root = new DockPanel { Margin = new Thickness(18) };
        var header = new TextBlock { Text = "Voltra v0.2.0", FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = accent, Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var closeBtn = new Button { Content = english ? "Close" : "Закрыть", MinWidth = 92, Padding = new Thickness(12, 6, 12, 6), Background = System.Windows.Media.Brushes.Transparent, Foreground = accent, BorderBrush = accent, BorderThickness = new Thickness(1) };
        closeBtn.Click += (_, _) => Close(); footer.Children.Add(closeBtn);
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var body = new StackPanel();
        foreach (string line in items) body.Children.Add(new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8), Foreground = muted });
        root.Children.Add(new Border { Background = card, CornerRadius = new CornerRadius(10), Padding = new Thickness(14), Child = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        Content = root;
    }

    private static SolidColorBrush BrushOf(ThemePalette palette, string fallbackHex, params string[] names)
    {
        foreach (string n in names)
        {
            var v = typeof(ThemePalette).GetProperty(n?.Trim() ?? "")?.GetValue(palette);
            if (v is SolidColorBrush b) return b;
            if (v is Color c) return new SolidColorBrush(c);
            if (v is string s && s.Length >= 4) { try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); } catch { } }
        }
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
    }
}
