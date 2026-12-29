using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Voltra.UI;

public static class TermsGate
{
    private static string FlagPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Voltra",
        "terms_accepted.flag");

    private static string LoadTermsText(bool isEn)
    {
        try
        {
            var asm = typeof(TermsGate).Assembly;
            string? resName = asm.GetManifestResourceNames().FirstOrDefault(n =>
                n.EndsWith("TERMS.md", StringComparison.OrdinalIgnoreCase));
            if (resName is not null)
            {
                using Stream? s = asm.GetManifestResourceStream(resName);
                if (s is not null)
                {
                    using StreamReader sr = new(s, Encoding.UTF8);
                    string raw = sr.ReadToEnd().Trim();
                    if (raw.Length > 0)
                    {
                        string cleaned = Regex.Replace(raw, @"(?m)^#+\s*", "").Replace("`", "").Replace("**", "");
                        return Regex.Replace(cleaned, @"(?m)^-\s+", "• ").Trim();
                    }
                }
            }
        }
        catch { }

        return isEn
            ? "Voltra (SunHills) is provided as-is under All Rights Reserved (Source-Available). You may use the official Voltra.exe build on your PC without redistributing modified binaries. By clicking Accept, you agree to these terms."
            : "Программа Voltra (SunHills) предоставляется «как есть» по модели All Rights Reserved (исходный код открыт для ознакомления). Разрешено личное использование официальной сборки Voltra.exe без перезалива изменённых файлов. Нажимая «Принимаю», вы соглашаетесь с условиями.";
    }

    public static bool EnsureAccepted(Window owner, bool isEn)
    {
        if (File.Exists(FlagPath))
            return true;

        bool accepted = false;
        Window dlg = new()
        {
            Title = isEn ? "Terms of Use — Voltra" : "Пользовательское соглашение — Voltra",
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            WindowStartupLocation = WindowStartupLocation.Manual,
            ShowInTaskbar = false,
            Owner = owner,
            ResizeMode = ResizeMode.NoResize,
            Opacity = 0,
            UseLayoutRounding = true
        };
        void SyncToOwner()
        {
            if (owner.WindowState == WindowState.Maximized)
            {
                dlg.WindowState = WindowState.Maximized;
            }
            else
            {
                dlg.WindowState = WindowState.Normal;
                dlg.Left = owner.Left;
                dlg.Top = owner.Top;
                dlg.Width = Math.Max(400, owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width);
                dlg.Height = Math.Max(300, owner.ActualHeight > 0 ? owner.ActualHeight : owner.Height);
            }
        }
        SyncToOwner();
        EventHandler syncHandler = (_, _) => SyncToOwner();
        SizeChangedEventHandler sizeHandler = (_, _) => SyncToOwner();
        owner.LocationChanged += syncHandler;
        owner.SizeChanged += sizeHandler;
        owner.StateChanged += syncHandler;
        dlg.Closed += (_, _) =>
        {
            owner.LocationChanged -= syncHandler;
            owner.SizeChanged -= sizeHandler;
            owner.StateChanged -= syncHandler;
        };
        Border shell = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1) };
        shell.SetResourceReference(Border.BackgroundProperty, "BrushWindowBg");
        shell.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");

        Grid rootGrid = new();
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38, GridUnitType.Pixel) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        Border topBar = new() { CornerRadius = new CornerRadius(12, 12, 0, 0), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(14, 0, 8, 0) };
        topBar.SetResourceReference(Border.BackgroundProperty, "BrushSidebarBg");
        topBar.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");

        Grid barGrid = new();
        StackPanel brandRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        try
        {
            brandRow.Children.Add(new System.Windows.Controls.Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/voltra_app.png")), Width = 18, Height = 18, Margin = new Thickness(0, 0, 8, 0) });
        }
        catch { }
        TextBlock brandTxt = new() { Text = "VOLTRA v0.2.0", FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        brandTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        brandRow.Children.Add(brandTxt);
        barGrid.Children.Add(brandRow);

        System.Windows.Controls.Button closeBtn = new() { Content = "×", Width = 30, Height = 26, FontSize = 15, Padding = new Thickness(0), HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0) };
        closeBtn.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "BrushTextMuted");
        closeBtn.Click += (_, _) => { accepted = false; dlg.DialogResult = false; };
        barGrid.Children.Add(closeBtn);
        topBar.Child = barGrid;
        Grid.SetRow(topBar, 0);
        rootGrid.Children.Add(topBar);

        Grid layout = new() { Margin = new Thickness(32, 24, 32, 28), MaxWidth = 900, MaxHeight = 620, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        TextBlock hdr = new() { Text = isEn ? "Terms of Use" : "Пользовательское соглашение", FontSize = 20, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
        hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        Grid.SetRow(hdr, 0);
        layout.Children.Add(hdr);

        TextBlock sub = new() { Text = isEn ? "Please review and accept the terms before first use." : "Ознакомьтесь с условиями перед первым запуском программы.", FontSize = 12, TextAlignment = TextAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 14) };
        sub.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        Grid.SetRow(sub, 1);
        layout.Children.Add(sub);

        TextBlock body = new() { Text = LoadTermsText(isEn), FontSize = 12.5, LineHeight = 18.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Left };
        body.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        Border card = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(20, 16, 20, 16), Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = body } };
        card.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        card.SetResourceReference(Border.BorderBrushProperty, "BrushAccent"); card.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 36, Opacity = 0.55, Color = (dlg.TryFindResource("BrushAccent") as System.Windows.Media.SolidColorBrush)?.Color ?? System.Windows.Media.Color.FromRgb(47, 193, 255) };
                Border glowHalo = new()
        {
            CornerRadius = new CornerRadius(14),
            Margin = new Thickness(38, 30, 38, 30),
            Opacity = 0.34,
            IsHitTestVisible = false,
            Effect = new System.Windows.Media.Effects.BlurEffect
            {
                Radius = 46,
                KernelType = System.Windows.Media.Effects.KernelType.Gaussian
            }
        };
        glowHalo.SetResourceReference(Border.BackgroundProperty, "BrushAccent");
        card.Margin = new Thickness(38, 30, 38, 30);
        Grid.SetRow(glowHalo, 2);
        layout.Children.Add(glowHalo);
        Grid.SetRow(card, 2);
        layout.Children.Add(card);

        StackPanel btns = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 0) };
        System.Windows.Controls.Button acceptBtn = new() { Content = isEn ? "Accept" : "Принимаю", MinWidth = 144, Margin = new Thickness(0, 0, 12, 0) };
        acceptBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
        acceptBtn.Click += (_, _) => { accepted = true; Directory.CreateDirectory(Path.GetDirectoryName(FlagPath)!); File.WriteAllText(FlagPath, DateTime.UtcNow.ToString("O")); dlg.DialogResult = true; };
        System.Windows.Controls.Button declineBtn = new() { Content = isEn ? "Decline" : "Отказываюсь", MinWidth = 144 };
        declineBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        declineBtn.Click += (_, _) => { accepted = false; dlg.DialogResult = false; };
        btns.Children.Add(acceptBtn);
        btns.Children.Add(declineBtn);
        Grid.SetRow(btns, 3);
        layout.Children.Add(btns);

        Grid.SetRow(layout, 1);
        rootGrid.Children.Add(layout);
        shell.Child = rootGrid;
        dlg.Content = shell;
        dlg.Loaded += (_, _) => dlg.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        dlg.ShowDialog();
        return accepted;
    }
}
