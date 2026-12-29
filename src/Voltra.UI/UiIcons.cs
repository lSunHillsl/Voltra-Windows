using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Voltra.UI;

public static class UiIcons
{
    public static UIElement Tinted(string fileName, double size, string brushKey = "BrushTextPrimary", Thickness margin = default)
    {
        BitmapImage bmp = new();
        bmp.BeginInit();
        bmp.UriSource = new Uri("pack://application:,,,/Assets/" + fileName);
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.EndInit();
        bmp.Freeze();

        ImageBrush mask = new(bmp) { Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(mask, BitmapScalingMode.HighQuality);

        double dim = size <= 12 ? Math.Round(size * 1.15) : Math.Max(17, Math.Round(size * 1.28));
        System.Windows.Shapes.Rectangle glyph = new()
        {
            Width = dim,
            Height = dim,
            Margin = margin,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
            OpacityMask = mask
        };
        RenderOptions.SetBitmapScalingMode(glyph, BitmapScalingMode.HighQuality);
        glyph.SetResourceReference(Shape.FillProperty, brushKey);
        return glyph;
    }
}