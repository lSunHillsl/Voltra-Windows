using Control = System.Windows.Controls.Control;
using ProgressBar = System.Windows.Controls.ProgressBar;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
namespace Voltra.UI;
public sealed class RollbackOverlayWindow : Window
{
    private readonly ProgressBar _bar;
    // Показывает спокойный экран возврата параметров перед карточкой итогов сессии.
    public RollbackOverlayWindow(bool isEn)
    {
        Width = 380; Height = 136; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true; ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "BrushSurface");
        SetResourceReference(BorderBrushProperty, "BrushBorder");
        BorderThickness = new Thickness(1);
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 18, 24, 18) };
        var title = new TextBlock { Text = isEn ? "Restoring system settings..." : "Возвращаем исходные параметры...", FontSize = 14, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
        title.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        stack.Children.Add(title);
        _bar = new ProgressBar { Height = 5, Minimum = 0, Maximum = 100, Value = 0, BorderThickness = new Thickness(0), Margin = new Thickness(0, 14, 0, 0) };
        _bar.SetResourceReference(Control.ForegroundProperty, "BrushAccent");
        _bar.SetResourceReference(Control.BackgroundProperty, "BrushBorder");
        stack.Children.Add(_bar);
        Content = stack;
    }
    // Запускает плавную полосу отката и закрывает окно перед показом итогов.
    public async Task PlayAndCloseAsync(bool animate)
    {
        Show();
        if (animate)
        {
            var anim = new DoubleAnimation(0, 100, TimeSpan.FromMilliseconds(1600)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            _bar.BeginAnimation(RangeBase.ValueProperty, anim);
            await Task.Delay(1650);
        }
        else { _bar.Value = 100; await Task.Delay(350); }
        Close();
    }
}