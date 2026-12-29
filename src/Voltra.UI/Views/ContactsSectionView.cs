using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace Voltra.UI.Views;

public static class ContactsSectionView
{
    public static StackPanel Build(bool isEn)
    {
        StackPanel root = new();

        Border MakeCard(string iconFile, string hdrRu, string hdrEn, string bodyRu, string bodyEn, UIElement? extra = null)
        {
            StackPanel sp = new();
            StackPanel hdrRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hdrRow.Children.Add(UiIcons.Tinted(iconFile, 14, "BrushAccent", new Thickness(0, 0, 7, 0)));
            TextBlock h = new() { Text = isEn ? hdrEn : hdrRu, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            h.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
            hdrRow.Children.Add(h);
            sp.Children.Add(hdrRow);

            TextBlock b = new()
            {
                Text = isEn ? bodyEn : bodyRu,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, extra is null ? 0 : 12)
            };
            b.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
            sp.Children.Add(b);
            if (extra is not null) sp.Children.Add(extra);

            Border card = new()
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18),
                Margin = new Thickness(0, 0, 0, 12),
                Child = sp
            };
            card.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
            card.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            return card;
        }

        StackPanel links = new() { Orientation = System.Windows.Controls.Orientation.Horizontal };
        System.Windows.Controls.Button LinkBtn(string title, string url)
        {
            System.Windows.Controls.Button btn = new() { Content = title, MinWidth = 132, Margin = new Thickness(0, 0, 8, 0) };
            btn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            btn.Click += (_, _) => Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            return btn;
        }

        links.Children.Add(LinkBtn("GitHub", AppUpdater.ReleasesUrl));
        links.Children.Add(LinkBtn("Telegram", AppUpdater.TelegramUrl));
        root.Children.Add(MakeCard("nav_contacts.png", "Официальные площадки", "Official links", "Релизы, исходный код для ознакомления и заметки об обновлениях.", "Releases, source-available repository, and patch notes.", links));
        root.Children.Add(MakeCard("nav_license.png", "Лицензия и заимствование кода", "License and code reuse", "Voltra (SunHills) распространяется по модели All Rights Reserved. Обзоры разрешены со ссылкой на оригинал без перезалива изменённых Voltra.exe; запрос на код описан в PERMISSION.md.", "Voltra (SunHills) is All Rights Reserved (Source-Available). Reviews are welcome with a link to the original repo and without re-uploading modified Voltra.exe; see PERMISSION.md for reuse requests."));
        return root;
    }
}