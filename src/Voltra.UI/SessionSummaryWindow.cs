using Clipboard = System.Windows.Clipboard;
using Brushes = System.Windows.Media.Brushes;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Button = System.Windows.Controls.Button;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Voltra.UI;
public sealed class SessionSummaryWindow : Window
{
    public SessionSummaryWindow(string gameTitle, string durationText, string fpsText, string renderText, string cleanupText, bool isEn)
    {
        Title = isEn ? "Session Summary" : "Итоги сессии";
        Width = 420; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Border card = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(20) };
        card.SetResourceReference(Border.BackgroundProperty, "BrushWindowBg");
        card.SetResourceReference(Border.BorderBrushProperty, "BrushAccent");
        StackPanel root = new();
        TextBlock hdr = new() { Text = gameTitle, FontSize = 18, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        root.Children.Add(hdr);
        Grid grid = new() { Margin = new Thickness(0, 14, 0, 14) };
        grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition()); grid.RowDefinitions.Add(new RowDefinition());
        void Tile(int r, int c, string cap, string val)
        {
            StackPanel sp = new();
            TextBlock cl = new() { Text = cap, FontSize = 11 }; cl.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
            TextBlock vl = new() { Text = val, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 0) }; vl.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            sp.Children.Add(cl); sp.Children.Add(vl);
            Border b = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(c == 0 ? 0 : 4, r == 0 ? 0 : 4, c == 1 ? 0 : 4, r == 1 ? 0 : 4), Child = sp };
            b.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg"); b.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            Grid.SetRow(b, r); Grid.SetColumn(b, c); grid.Children.Add(b);
        }
        Tile(0, 0, isEn ? "Duration" : "Время в игре", durationText);
        Tile(0, 1, "FPS / 1% Low", fpsText);
        Tile(1, 0, isEn ? "Render" : "Рендер", renderText);
        Tile(1, 1, isEn ? "Cleanup" : "Возврат файлов", cleanupText);
        root.Children.Add(grid);
        StackPanel row = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        Button copyBtn = new() { Content = isEn ? "Copy PNG" : "Копировать PNG", Margin = new Thickness(0, 0, 8, 0) };
        copyBtn.SetResourceReference(StyleProperty, "VoltraPrimaryButton");
        copyBtn.Click += (s, e) => { int w = Math.Max(1, (int)card.ActualWidth); int h = Math.Max(1, (int)card.ActualHeight); RenderTargetBitmap rtb = new(w, h, 96, 96, PixelFormats.Pbgra32); rtb.Render(card); Clipboard.SetImage(rtb); copyBtn.Content = isEn ? "Copied" : "Скопировано"; };
        Button closeBtn = new() { Content = isEn ? "Close" : "Закрыть" };
        closeBtn.Click += (s, e) => Close();
        row.Children.Add(copyBtn); Button saveBtn = new() { Content = isEn ? "Save PNG" : "Сохранить PNG", Margin = new Thickness(0, 0, 8, 0) }; saveBtn.Click += (s, e) => { int w = Math.Max(1, (int)card.ActualWidth); int h = Math.Max(1, (int)card.ActualHeight); RenderTargetBitmap rtb = new(w, h, 96, 96, PixelFormats.Pbgra32); rtb.Render(card); PngBitmapEncoder enc = new(); enc.Frames.Add(BitmapFrame.Create(rtb)); string target = string.Empty; if (System.IO.Directory.Exists(Voltra.Core.StoragePaths.DefaultLogsDir)) { target = System.IO.Path.Combine(Voltra.Core.StoragePaths.DefaultLogsDir, $"voltra_session_{DateTime.Now:yyyyMMdd_HHmmss}.png"); } else { Microsoft.Win32.SaveFileDialog dlg = new() { Filter = "PNG (*.png)|*.png", FileName = $"voltra_session_{DateTime.Now:yyyyMMdd_HHmmss}.png" }; if (dlg.ShowDialog() == true) target = dlg.FileName; } if (target.Length != 0) { using System.IO.FileStream fs = System.IO.File.Create(target); enc.Save(fs); saveBtn.Content = isEn ? "Saved" : "Сохранено"; } }; row.Children.Add(saveBtn);  row.Children.Add(closeBtn);
        root.Children.Add(row); card.Child = root; Content = card;
    }

    // Возвращает строку со свежим замером FPS после старта сессии.
    private static string FormatLatestFpsLine(System.DateTime sinceLocal, string? customFolder = null) { var fps = Voltra.Core.FpsLogReader.ReadLatestSince(sinceLocal, customFolder); return fps == null ? "" : $"FPS ({fps.SourceName}): {fps.Average} сред | {fps.Min} мин | {fps.Max} макс | 1% Low: {fps.Low1}"; }
}