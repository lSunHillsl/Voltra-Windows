using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Voltra.Core;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using ListBox = System.Windows.Controls.ListBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Voltra.UI.Views;

public static class GamesSectionView
{
        // Автоматически находит рабочий .exe игры в библиотеках Steam (включая глубокие подпапки вроде ph_ft\work\bin\x64).
    private static string AutoFindGameExe(string gameName, string currentExe)
    {
        if (!string.IsNullOrWhiteSpace(currentExe) && File.Exists(currentExe))
            return currentExe;

        string normName = new string(gameName.Where(char.IsLetterOrDigit).ToArray());
        var candidates = new List<string>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;
            foreach (string steamCommon in new[]
            {
                Path.Combine(drive.RootDirectory.FullName, "SteamLibrary", "steamapps", "common"),
                Path.Combine(drive.RootDirectory.FullName, "Program Files (x86)", "Steam", "steamapps", "common"),
                Path.Combine(drive.RootDirectory.FullName, "Games")
            })
            {
                if (!Directory.Exists(steamCommon)) continue;
                foreach (string dir in Directory.EnumerateDirectories(steamCommon))
                {
                    string folderNorm = new string(Path.GetFileName(dir).Where(char.IsLetterOrDigit).ToArray());
                    if (folderNorm.Length < 4 || normName.Length < 4) continue;
                    if (!folderNorm.Contains(normName, StringComparison.OrdinalIgnoreCase) &&
                        !normName.Contains(folderNorm, StringComparison.OrdinalIgnoreCase))
                        continue;

                    try
                    {
                        foreach (string exe in Directory.EnumerateFiles(dir, "*.exe", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 5, IgnoreInaccessible = true }))
                        {
                            string bn = Path.GetFileNameWithoutExtension(exe);
                            if (bn.Contains("crash", StringComparison.OrdinalIgnoreCase) ||
                                bn.Contains("unins", StringComparison.OrdinalIgnoreCase) ||
                                bn.Contains("redist", StringComparison.OrdinalIgnoreCase) ||
                                bn.Contains("dxsetup", StringComparison.OrdinalIgnoreCase) ||
                                bn.Contains("vconsole", StringComparison.OrdinalIgnoreCase))
                                continue;
                            candidates.Add(exe);
                        }
                    }
                    catch { }
                }
            }
        }

        return candidates
            .OrderByDescending(p => Path.GetFileNameWithoutExtension(p).Contains("x64", StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(p).Contains("Shipping", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(p => { try { return new FileInfo(p).Length; } catch { return 0L; } })
            .FirstOrDefault() ?? currentExe;
    }

    private static string FormatStore(string rawLauncher)
    {
        if (string.IsNullOrWhiteSpace(rawLauncher)) return "";
        if (rawLauncher.StartsWith("steam://", StringComparison.OrdinalIgnoreCase)) return "Steam";
        if (rawLauncher.StartsWith("com.epicgames", StringComparison.OrdinalIgnoreCase)) return "Epic";
        if (rawLauncher.Contains("HoYo", StringComparison.OrdinalIgnoreCase)) return "HoYoPlay";
        if (rawLauncher.Contains("SilverPalace", StringComparison.OrdinalIgnoreCase)) return "Launcher";
        if (rawLauncher.Trim() is "·" or "-") return "";
        string clean = Path.GetFileNameWithoutExtension(rawLauncher).Trim(' ', '·', '-', '.'); return clean.Any(char.IsLetterOrDigit) ? clean : "";
    }

    private static string ResolveGroup(InstalledGameEntry g)
    {
        if (g.Name.Contains("Forza Horizon", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("ARC Raiders", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Sea of Thieves", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Counter-Strike", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Deadlock", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Battlefield", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("HELLDIVERS", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("World of Tanks", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Мир танков", StringComparison.OrdinalIgnoreCase))
            return "Blocked";
        if (g.Name.Contains("Subnautica 2", StringComparison.OrdinalIgnoreCase) ||
            g.Name.Contains("Valheim", StringComparison.OrdinalIgnoreCase))
            return "Coop";
        return g.Policy;
    }

    public static UIElement Build(bool isEn)
    {
        var app = (App)System.Windows.Application.Current;
        VoltraSettings settings = app.Settings;
        List<InstalledGameEntry> library = [.. GameLibraryScanner.GetCached()];
        string activeFilter = "All";

        Grid root = new();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        WrapPanel bar = new() { Margin = new Thickness(0, 0, 0, 10) };
        Grid searchWrap = new() { Width = 185, Margin = new Thickness(0, 0, 8, 4), VerticalAlignment = VerticalAlignment.Center };
        TextBox searchBox = new() { Height = 28, Padding = new Thickness(8, 2, 8, 2), BorderThickness = new Thickness(1), VerticalContentAlignment = VerticalAlignment.Center };
        searchBox.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushWindowBg");
        searchBox.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "BrushTextPrimary");
        searchBox.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrushBorder");
        searchBox.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "BrushAccent");
        TextBlock cue = new() { Text = isEn ? "Search..." : "Поиск...", FontSize = 12, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        cue.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        searchWrap.Children.Add(searchBox);
        searchWrap.Children.Add(cue);
        bar.Children.Add(searchWrap);

        Grid split = new();
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12, GridUnitType.Pixel) });
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        ListBox list = new()
        {
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4),
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Top,
            FlowDirection = System.Windows.FlowDirection.LeftToRight
        };
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        list.MinHeight = 140;
        void SyncGamesListHeight()
        {
            double hostH = 0;
            DependencyObject? cur = list;
            while (cur is not null)
            {
                cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
                if (cur is ScrollViewer sv && sv.ViewportHeight > 120)
                {
                    hostH = sv.ViewportHeight;
                    break;
                }
            }
            if (hostH <= 0)
            {
                var mw = System.Windows.Application.Current?.MainWindow;
                hostH = mw is not null && mw.ActualHeight > 0 ? mw.ActualHeight - 130 : SystemParameters.WorkArea.Height * 0.72;
            }
            list.VerticalAlignment = VerticalAlignment.Top;
            double matchH = 0;
            if (list.Parent is Grid parentGrid)
            {
                foreach (UIElement ch in parentGrid.Children)
                {
                    if (!ReferenceEquals(ch, list) && ch is FrameworkElement fe && fe.ActualHeight > matchH)
                        matchH = fe.ActualHeight;
                }
            }
            double fitWin = Math.Max(140, Math.Floor(hostH - 62));
            list.Height = double.NaN;
            double targetH = fitWin;
            list.Height = targetH;
            list.MaxHeight = targetH;
        }
        list.Loaded += (_, _) =>
        {
            SyncGamesListHeight();
            if (list.Parent is Grid pg)
            {
                foreach (UIElement ch in pg.Children)
                {
                    if (!ReferenceEquals(ch, list) && ch is FrameworkElement fe)
                        fe.SizeChanged += (_, _) => SyncGamesListHeight();
                }
            }
            if (System.Windows.Application.Current?.MainWindow is { } mwResize)
            {
                mwResize.SizeChanged += (_, _) => list.Dispatcher.BeginInvoke(SyncGamesListHeight, System.Windows.Threading.DispatcherPriority.Loaded);
                mwResize.StateChanged += (_, _) => list.Dispatcher.BeginInvoke(SyncGamesListHeight, System.Windows.Threading.DispatcherPriority.Loaded);
            }
        };
        list.PreviewMouseWheel += (_, we) =>
        {
            if (System.Windows.Media.VisualTreeHelper.GetChildrenCount(list) > 0 &&
                System.Windows.Media.VisualTreeHelper.GetChild(list, 0) is Decorator dec &&
                dec.Child is ScrollViewer sv)
            {
                sv.ScrollToVerticalOffset(sv.VerticalOffset - (we.Delta / 6.0));
                we.Handled = true;
            }
        };
        list.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "BrushSurfaceBg");
        list.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrushBorder");
        list.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "BrushTextPrimary");

        StackPanel detail = new();
        Border detailCard = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = detail } };
        detailCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        detailCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
        List<InstalledGameEntry> shown = [];
        void PaintDetail(InstalledGameEntry? g)
        {
            detail.Children.Clear();
            if (g is null)
            {
                TextBlock empty = new() { Text = isEn ? "Select a game on the left." : "Выберите игру в списке слева." };
                empty.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
                detail.Children.Add(empty);
                return;
            }
            string resolvedExe = AutoFindGameExe(g.Name, g.ExePath); if (!string.Equals(resolvedExe, g.ExePath, StringComparison.OrdinalIgnoreCase) && File.Exists(resolvedExe)) g = g with { ExePath = resolvedExe };
            string grp = ResolveGroup(g);
            bool blocked = grp == "Blocked";

            TextBlock title = new() { Text = g.Name, FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            title.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            TextBlock sub = new() { Text = $"{FormatStore(g.LaunchUri)} · {g.ExePath}", FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

            TextBlock statusMsg = new() { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6), Visibility = Visibility.Collapsed };
            statusMsg.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

            WrapPanel actions = new() { Margin = new Thickness(0, 0, 0, 2) };
            Button embedBtn = new()
            {
                Content = isEn ? "Enable mod for game" : "Встроить мод в игру",
                IsEnabled = !blocked,
                Margin = new Thickness(0, 0, 8, 6),
                ToolTip = blocked
                    ? (isEn ? "Disabled for online games with anti-cheat." : "Недоступно для сетевых игр с античитом.")
                    : (isEn ? "Attaches the selected archive for one session with *.gb_bak backup." : "Подключает выбранный архив на одну сессию с резервом *.gb_bak.")
            };
            embedBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
            embedBtn.Click += (_, _) =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Archives (*.zip;*.7z;*.rar)|*.zip;*.7z;*.rar" };
                if (dlg.ShowDialog() == true)
                {
                    settings.CustomDownloadsDir = Path.GetDirectoryName(dlg.FileName) ?? settings.CustomDownloadsDir;
                    settings.LastGameExePath = g.ExePath;
                    JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                    statusMsg.Visibility = Visibility.Visible; statusMsg.Text = (isEn ? "Ready for next session: " : "Встроено на следующую сессию: ") + Path.GetFileName(dlg.FileName);
                }
            };

            Button altBtn = new() { Content = isEn ? "Alt. launch (.exe)" : "Альт. запуск (.exe)", Margin = new Thickness(0, 0, 8, 6) };
            altBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            altBtn.Click += (_, _) =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Programs (*.exe;*.bat)|*.exe;*.bat" };
                if (dlg.ShowDialog() == true)
                {
                    var overrides = JsonStore.ReadOrDefault(StoragePaths.OverridesFile, static () => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
                    overrides[g.Name] = dlg.FileName;
                    JsonStore.WriteAtomic(StoragePaths.OverridesFile, overrides);
                    statusMsg.Visibility = Visibility.Visible; statusMsg.Text = (isEn ? "Alt. launch saved: " : "Альт. запуск сохранён: ") + Path.GetFileName(dlg.FileName);
                }
            };

            actions.Children.Add(embedBtn);
            actions.Children.Add(altBtn);
            bool nowFav = settings.Favorites.Any(f => string.Equals(f.Name, g.Name, StringComparison.OrdinalIgnoreCase));
            Button favBtn = new()
            {
                Content = nowFav ? (isEn ? "★ In favorites" : "★ В избранном") : (isEn ? "☆ Favorite" : "☆ В избранное"),
                Margin = new Thickness(0, 0, 8, 6)
            };
            favBtn.SetResourceReference(FrameworkElement.StyleProperty, nowFav ? "VoltraPrimaryButton" : "VoltraButton");
            favBtn.Click += (_, _) =>
            {
                int existingIdx = settings.Favorites.FindIndex(f => string.Equals(f.Name, g.Name, StringComparison.OrdinalIgnoreCase));
                if (existingIdx >= 0)
                {
                    settings.Favorites.RemoveAt(existingIdx);
                }
                else
                {
                    var itemType = settings.Favorites.GetType().GetGenericArguments()[0];
                    object entry = Activator.CreateInstance(itemType)!;
                    itemType.GetProperty("Name")?.SetValue(entry, g.Name);
                    itemType.GetProperty("NormalizedExePath")?.SetValue(entry, VoltraSettings.NormalizeExePath(g.ExePath));
                    itemType.GetProperty("Source")?.SetValue(entry, g.Source);
                    settings.Favorites.GetType().GetMethod("Add")!.Invoke(settings.Favorites, [entry]);
                }
                JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                Refill();
            };

            bool nowHid = settings.HiddenGames.Any(h => string.Equals(h, g.Name, StringComparison.OrdinalIgnoreCase));
            Button hideBtn = new()
            {
                Content = nowHid ? (isEn ? "Unhide" : "Вернуть из скрытых") : (isEn ? "Hide" : "Скрыть"),
                Margin = new Thickness(0, 0, 8, 6)
            };
            hideBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            hideBtn.Click += (_, _) =>
            {
                if (nowHid)
                    settings.HiddenGames.RemoveAll(h => string.Equals(h, g.Name, StringComparison.OrdinalIgnoreCase));
                else
                    settings.HiddenGames.Add(g.Name);
                JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                Refill();
            };

            actions.Children.Add(favBtn);
            actions.Children.Add(hideBtn);
            detail.Children.Add(title);
            detail.Children.Add(sub);
            detail.Children.Add(actions);
            if (blocked)
                statusMsg.Visibility = Visibility.Visible; statusMsg.Text = isEn ? "Online / anti-cheat game: DLL-proxy mods are blocked for safety." : "Сетевая игра с античитом: подмена DLL заблокирована для безопасности.";
            detail.Children.Add(statusMsg);
            detail.Children.Add(FrameGenPanelBuilder.Build(g, settings, isEn));
        }

        void Refill()
        {
            string q = searchBox.Text.Trim();
            cue.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            list.Items.Clear();
            shown.Clear();
            var ordered = library
                .OrderBy(x => ResolveGroup(x) switch { "Safe" => 0, "Coop" => 1, "Hybrid" => 2, _ => 3 })
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var g in ordered)
            {
                if (q.Length > 0 && !g.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
                string grpKey = ResolveGroup(g);
                bool isFav = settings.Favorites.Any(f => string.Equals(f.Name, g.Name, StringComparison.OrdinalIgnoreCase));
                bool isHid = settings.HiddenGames.Any(h => string.Equals(h, g.Name, StringComparison.OrdinalIgnoreCase));
                if (activeFilter == "Fav" && !isFav) continue;
                if (activeFilter == "Hidden" && !isHid) continue;
                if (activeFilter == "Notes" && grpKey == "Safe") continue;
                if (activeFilter != "Hidden" && isHid) continue;
                string grp = grpKey switch { "Safe" => (isEn ? "single" : "одиночная"), "Coop" => (isEn ? "co-op" : "кооп"), "Hybrid" => (isEn ? "story + online" : "сюжет + онлайн"), _ => (isEn ? "online / anti-cheat" : "онлайн / античит") };
                shown.Add(g);
                string cleanStore = new string((FormatStore(g.Source) ?? "").Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()).Trim(); list.Items.Add(new ListBoxItem { FlowDirection = System.Windows.FlowDirection.LeftToRight, Content = string.Join("  ·  ", new[] { $"{(isFav ? "★ " : "")}{g.Name}", cleanStore, grp }.Where(x => x.Length > 0)) });
            }
            if (shown.Count > 0) { list.SelectedIndex = 0; PaintDetail(shown[0]); }
            else PaintDetail(null);
        }

        foreach (var (key, ru, en) in new[] { ("All", "Все", "All"), ("Fav", "Избранное", "Favorites"), ("Hidden", "Скрытые", "Hidden"), ("Notes", "С нюансами", "With notes") })
        {
            string k = key;
            Button fb = new() { Content = isEn ? en : ru, Margin = new Thickness(0, 0, 6, 4) };
            fb.SetResourceReference(FrameworkElement.StyleProperty, k == "All" ? "VoltraPrimaryButton" : "VoltraPillButton");
            fb.Click += (_, _) => { activeFilter = k; Refill(); };
            fb.Tag = "filter"; bar.Children.Add(fb);
        }

        Button addBtn = new() { Content = isEn ? "+ Game / launcher" : "+ Игра / лаунчер", Margin = new Thickness(4, 0, 6, 4) };
        addBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        addBtn.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Programs (*.exe)|*.exe" };
            if (dlg.ShowDialog() == true)
            {
                settings.LastGameExePath = dlg.FileName; JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                library = [.. GameLibraryScanner.GetCached()];
                Refill();
            }
                foreach (System.Windows.UIElement ch in bar.Children) { if (ch is System.Windows.Controls.Button pill && pill.Tag is string) pill.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPillButton"); }
        };
        bar.Children.Add(addBtn);

        Button refBtn = new() { Content = new System.Windows.Controls.Border { Tag = "nav_refresh_spin", Child = UiIcons.Tinted("nav_refresh.png", 14, "BrushTextPrimary"), RenderTransformOrigin = new System.Windows.Point(0.5, 0.5), RenderTransform = new System.Windows.Media.RotateTransform(0) }, Width = 30, Padding = new Thickness(0), Margin = new Thickness(0, 0, 0, 4), ToolTip = isEn ? "Rescan games" : "Обновить список игр" };
        refBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        refBtn.Click += (_, _) => { if (refBtn.Content is System.Windows.Controls.Border refWrap && refWrap.RenderTransform is System.Windows.Media.RotateTransform spinRt) spinRt.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(360))); };
            refBtn.Click += (_, _) => { library = [.. GameLibraryScanner.RefreshCache()]; Refill(); };
        bar.Children.Add(refBtn);
        void PaintFilterPills(object activeBtn)
        {
            foreach (System.Windows.UIElement el in bar.Children)
            {
                if (el is System.Windows.Controls.Button pb && pb.Tag is string)
                    pb.SetResourceReference(FrameworkElement.StyleProperty, ReferenceEquals(pb, activeBtn) ? "VoltraPrimaryButton" : "VoltraPillButton");
            }
        }
        foreach (System.Windows.UIElement el in bar.Children)
        {
            if (el is System.Windows.Controls.Button pb && pb.Tag is string)
                pb.Click += (sObj, _) => PaintFilterPills(sObj);
        }

        searchBox.TextChanged += (_, _) => Refill();
        list.SelectionChanged += (_, _) => PaintDetail(list.SelectedIndex >= 0 && list.SelectedIndex < shown.Count ? shown[list.SelectedIndex] : null);

        Grid.SetColumn(list, 0);
        Grid.SetColumn(detailCard, 2);
        split.Children.Add(list);
        ScrollViewer detailScroll = new()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalAlignment = VerticalAlignment.Top,
            Content = detailCard
        };
        Grid.SetColumn(detailScroll, 2);
        void SyncDetailHeight()
        {
            DependencyObject? cur = detailScroll;
            while (cur is not null)
            {
                cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
                if (cur is ScrollViewer outer && outer.ViewportHeight > 120)
                {
                    outer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                    double detH = Math.Max(140, Math.Floor(outer.ViewportHeight - 38));
                    detailCard.MinHeight = 0; detailCard.Height = double.NaN; detailCard.VerticalAlignment = VerticalAlignment.Top;
                    detailScroll.MaxHeight = Math.Max(140, Math.Floor(outer.ViewportHeight - 86));
                    return;
                }
            }
            var mw = System.Windows.Application.Current?.MainWindow;
            double h = mw is not null && mw.ActualHeight > 0 ? mw.ActualHeight - 130 : SystemParameters.WorkArea.Height * 0.72;
            detailScroll.MaxHeight = double.PositiveInfinity;
        }
        detailScroll.Loaded += (_, _) =>
        {
            SyncDetailHeight();
            if (System.Windows.Application.Current?.MainWindow is { } mw)
            {
                mw.SizeChanged += (_, _) => detailScroll.Dispatcher.BeginInvoke(SyncDetailHeight, System.Windows.Threading.DispatcherPriority.Loaded);
                mw.StateChanged += (_, _) => detailScroll.Dispatcher.BeginInvoke(SyncDetailHeight, System.Windows.Threading.DispatcherPriority.Loaded);
            }
        };
        detailScroll.Unloaded += (_, _) =>
        {
            DependencyObject? cur = detailScroll;
            while (cur is not null)
            {
                cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
                if (cur is ScrollViewer outer)
                {
                    outer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                    break;
                }
            }
        };
        detailScroll.PreviewMouseWheel += (_, we) =>
        {
            if (detailScroll.ScrollableHeight <= 0) return;
            detailScroll.ScrollToVerticalOffset(detailScroll.VerticalOffset - we.Delta / 6.0);
            we.Handled = true;
        };
        split.Children.Add(detailScroll);
        Grid.SetRow(bar, 0);
        Grid.SetRow(split, 1);
        root.Children.Add(bar);
        root.Children.Add(split);
        Refill();
        return root;
    }
}
