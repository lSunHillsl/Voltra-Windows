using System;
using System.Windows;
using System.Windows.Controls;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
using ProgressBar = System.Windows.Controls.ProgressBar;
using Control = System.Windows.Controls.Control;
namespace Voltra.UI;
internal static class SessionStagePanel
{
    // Собирает полноразмерный экран загрузки, активного игрового режима или отката.
    internal static Border Build(string title, string stage, string details, bool showProgress, string actionText, Action onAction)
    {
        var card = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(28), BorderThickness = new Thickness(1) };
        card.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        card.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Center };
        var head = new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
        head.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        sp.Children.Add(head);
        var st = new TextBlock { Text = stage, FontSize = 13, Margin = new Thickness(0, 8, 0, 12), TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
        st.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        sp.Children.Add(st);
        if (showProgress)
        {
            var bar = new ProgressBar { Height = 6, IsIndeterminate = true, BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 14) };
            bar.SetResourceReference(Control.ForegroundProperty, "BrushAccent");
            bar.SetResourceReference(Control.BackgroundProperty, "BrushBorder");
            sp.Children.Add(bar);
        }
        if (details.Length != 0)
        {
            var info = new TextBlock { Text = details, FontSize = 12.5, LineHeight = 20, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) };
            info.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
            sp.Children.Add(info);
        }
        var btn = new Button { Content = actionText, Padding = new Thickness(16, 6, 16, 6), HorizontalAlignment = HorizontalAlignment.Center };
        btn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        btn.Click += (_, _) => onAction();
        sp.Children.Add(btn);
        card.Child = sp;
        return card;
    }
}