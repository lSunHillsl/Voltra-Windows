using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using Button = System.Windows.Controls.Button;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Voltra.Core;
namespace Voltra.UI.Views;
public static class FrameGenPanelBuilder
{
    private static Border Chip(string text, string hex)
    {
        Color c = (Color)ColorConverter.ConvertFromString(hex);
        TextBlock tb = new() { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(c) };
        return new Border { Background = new SolidColorBrush(Color.FromArgb(34, c.R, c.G, c.B)), BorderBrush = new SolidColorBrush(Color.FromArgb(110, c.R, c.G, c.B)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 3, 7, 3), Margin = new Thickness(0, 0, 5, 5), Child = tb };
    }
    public static StackPanel Build(InstalledGameEntry game, VoltraSettings settings, bool isEn)
    {
        StackPanel box = new() { Margin = new Thickness(0, 4, 0, 0) };
        TextBlock hdr = new() { Text = isEn ? FrameGenCatalog.FeatureTitleEn : FrameGenCatalog.FeatureTitleRu, FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        StackPanel hdrRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        hdrRow.Children.Add(UiIcons.Tinted("nav_framegen.png", 17, "BrushAccent", new Thickness(0, 0, 8, 0)));
        hdrRow.Children.Add(hdr);
        hdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        box.Children.Add(hdrRow);
        ComboBox pkgBox = new() { Margin = new Thickness(0, 0, 0, 8) };
        foreach (FrameGenPackageSpec p in FrameGenCatalog.Packages) pkgBox.Items.Add(p.DisplayName);
        if (pkgBox.Items.Count > 0 && !Equals(pkgBox.Items[0], isEn ? "No modification" : "Без модификации")) { pkgBox.Items.Insert(0, isEn ? "No modification" : "Без модификации"); pkgBox.SelectionChanged += (_, _) => { if (pkgBox.SelectedIndex == 0) { settings.StagedFrameGenArchivePath = ""; JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings); } }; } pkgBox.SelectedIndex = 0;
        box.Children.Add(pkgBox);
        WrapPanel badges = new() { Margin = new Thickness(0, 0, 0, 6) };
        box.Children.Add(badges);
        TextBlock pkgNote = new() { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        pkgNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        box.Children.Add(pkgNote);
        void Paint()
        {
            badges.Children.Clear();
            int pkgIdx = pkgBox.SelectedIndex - 1; FrameGenPackageSpec spec = FrameGenCatalog.Packages[Math.Clamp(pkgIdx, 0, FrameGenCatalog.Packages.Length - 1)]; pkgNote.Text = pkgIdx < 0 ? string.Empty : (isEn ? spec.FallbackNoteEn : spec.FallbackNoteRu);
            if (!File.Exists(game.ExePath)) { badges.Children.Add(Chip(isEn ? "No .exe" : "Нет .exe", "#F59E0B")); return; }
            GameDependencyReport rep = GameDependencyAudit.Inspect(game.ExePath, spec);
            badges.Children.Add(Chip(rep.HasStreamline2x ? "Streamline 2.x" : "Streamline: —", rep.HasStreamline2x ? "#2ED6A1" : "#8A94A0"));
            badges.Children.Add(Chip(rep.HasFidelityFxFg ? "FidelityFX FG" : "FidelityFX: —", rep.HasFidelityFxFg ? "#2ED6A1" : "#8A94A0"));
            badges.Children.Add(Chip(rep.HasXeSsFg ? "XeSS FG" : "XeSS: —", rep.HasXeSsFg ? "#2ED6A1" : "#8A94A0"));
            if (rep.IsReEngine) badges.Children.Add(Chip(rep.HasReFramework ? "REFramework OK" : "REFramework нужен", rep.HasReFramework ? "#2ED6A1" : "#F5C542"));
            badges.Children.Add(Chip("Proxy: " + rep.SuggestedProxyDll, "#38D9F5"));
        }
        var gpus = GpuDetector.DetectAll(); string gName = gpus.Length == 0 ? string.Empty : gpus[0].Name; bool isRtx40 = gName.Contains("RTX 40", StringComparison.OrdinalIgnoreCase); bool isRtx2030 = gName.Contains("RTX 20", StringComparison.OrdinalIgnoreCase) || gName.Contains("RTX 30", StringComparison.OrdinalIgnoreCase); string recTxt = isRtx40 ? (isEn ? "Recommended: native DLSS FG (2x) + Smooth Motion" : "Рекомендовано: штатный DLSS FG (2x) + Smooth Motion") : isRtx2030 ? (isEn ? "Recommended: MFG Unlocker / DLSSG SM86" : "Под вашу карту: MFG Unlocker / DLSSG SM86") : (isEn ? "Recommended: OptiScaler + dlssg-to-fsr3" : "Под вашу карту: OptiScaler + dlssg-to-fsr3"); badges.Children.Add(Chip(recTxt, "#9B87F5")); string wDir = string.IsNullOrWhiteSpace(settings.CustomDownloadsDir) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") : settings.CustomDownloadsDir; if (Directory.Exists(wDir)) { foreach (string z in Directory.GetFiles(wDir)) { string zn = Path.GetFileName(z); if ((zn.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || zn.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) || zn.EndsWith(".rar", StringComparison.OrdinalIgnoreCase)) && (zn.Contains("dlss", StringComparison.OrdinalIgnoreCase) || zn.Contains("optiscaler", StringComparison.OrdinalIgnoreCase) || zn.Contains("mfg", StringComparison.OrdinalIgnoreCase) || zn.Contains("sm86", StringComparison.OrdinalIgnoreCase))) { badges.Children.Add(Chip((isEn ? "Archive found: " : "Найден архив: ") + zn, "#38D9F5")); break; } } } pkgBox.SelectionChanged += (s, e) => Paint();
        Paint();
        string watchName = string.IsNullOrWhiteSpace(settings.CustomDownloadsDir) ? "Downloads" : Path.GetFileName(settings.CustomDownloadsDir.TrimEnd((char)92));
        StackPanel watchRow = new() { Orientation = Orientation.Horizontal };
        TextBlock wTxt = new() { Text = (isEn ? "Watch folder: " : "Папка наблюдения: ") + watchName, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), ToolTip = settings.CustomDownloadsDir };
        wTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        Button chBtn = new() { Content = isEn ? "Change" : "Изменить", Padding = new Thickness(8, 2, 8, 2), FontSize = 11.5 };
        chBtn.Click += (s, e) => { using System.Windows.Forms.FolderBrowserDialog fb = new(); if (fb.ShowDialog() == System.Windows.Forms.DialogResult.OK) { settings.CustomDownloadsDir = fb.SelectedPath; JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings); wTxt.Text = (isEn ? "Watch folder: " : "Папка наблюдения: ") + Path.GetFileName(fb.SelectedPath.TrimEnd((char)92)); wTxt.ToolTip = fb.SelectedPath; } };
        watchRow.Children.Add(wTxt);
        watchRow.Children.Add(chBtn); Button rfBtn = new() { Content = UiIcons.Tinted("nav_refresh.png", 12, "BrushTextPrimary"), Width = 24, Height = 22, Padding = new Thickness(0), Margin = new Thickness(6, 0, 0, 0), ToolTip = isEn ? "Rescan folder" : "Перечитать папку" }; rfBtn.Click += (s, e) => Paint(); watchRow.Children.Add(rfBtn); 
        box.Children.Add(watchRow);
        TextBlock fgGuideV2 = new() { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), LineHeight = 17 };
        fgGuideV2.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
        fgGuideV2.Text = isEn
            ? "How to use:\n1. Pick a package above (RTX 40: native DLSS FG / Smooth Motion; RTX 20-30: OptiScaler / DLSSG-to-FSR3).\n2. Drop a .zip/.7z/.rar archive (dlss, optiscaler, mfg, or sm06) into the watch folder above — Voltra detects the latest file automatically.\n3. Launch the game from Voltra: files apply for one session only with *.gb_bak backup.\n4. On game exit, Voltra removes added files and restores backups.\nNote: avoid DLL-proxy mods in online games with anti-cheat."
            : "Как пользоваться:\n1. Выберите пакет выше (RTX 40: штатный DLSS FG / Smooth Motion; RTX 20-30: OptiScaler / DLSSG-to-FSR3).\n2. Положите архив мода (.zip, .7z или .rar с dlss, optiscaler, mfg или sm06) в папку наблюдения выше — Voltra найдёт свежий файл автоматически (бейдж «Найден архив»).\n3. Запустите игру из Voltra: файлы подключатся только на одну сессию с резервом *.gb_bak.\n4. После выхода Voltra сама удалит добавленные файлы и вернёт резерв.\nНюанс: не ставьте моды подмены DLL в сетевые игры с античитом.";
                /* Одна контекстная кнопка скачивания выбранного пакета и живая подсказка про Streamline. */
        ComboBox? pkgCombo = box.Children.OfType<ComboBox>().FirstOrDefault();
        TextBlock needHint = new()
        {
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 2),
            LineHeight = 17
        };
        needHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");

        Button dlSelectedBtn = new()
        {
            Content = isEn ? "Download selected package" : "Скачать выбранный пакет",
            Margin = new Thickness(0, 4, 0, 4),
            Padding = new Thickness(12, 4, 12, 4),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Visibility = Visibility.Collapsed
        };
        dlSelectedBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");

                (string Platform, string Url) ResolvePackageSource(string pick)
        {
            if (pick.Contains("Enabler", StringComparison.OrdinalIgnoreCase))
                return ("Nexus Mods", string.Concat("https://", "www.nexusmods", ".com/site/mods/757?tab=files"));
            if (pick.Contains("OptiScaler", StringComparison.OrdinalIgnoreCase))
                return ("GitHub", string.Concat("https://", "github.com", "/optiscaler/OptiScaler/releases"));
            if (pick.Contains("fsr3", StringComparison.OrdinalIgnoreCase))
                return ("GitHub", string.Concat("https://", "github.com", "/Nukem9/dlssg-to-fsr3/releases"));
            return ("GitHub", string.Concat("https://", "github.com", "/optiscaler/OptiScaler/releases"));
        }

                Button dlStreamlineBtn = new()
        {
            Content = isEn ? "Download Streamline (GitHub)" : "Скачать Streamline (GitHub)",
            Margin = new Thickness(8, 4, 0, 4),
            Padding = new Thickness(12, 4, 12, 4),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Visibility = Visibility.Collapsed
        };
        dlStreamlineBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
        dlStreamlineBtn.Click += (_, _) =>
        {
            string slUrl = string.Concat("https://", "github.com", "/NVIDIA-RTX/Streamline/releases");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = slUrl, UseShellExecute = true });
        };

        WrapPanel dlRow = new() { Margin = new Thickness(0, 0, 0, 2) };

        bool HasStreamlineInWatchDir()
        {
            string watchDir = string.IsNullOrWhiteSpace(settings.CustomDownloadsDir)
                ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
                : settings.CustomDownloadsDir;
            if (!System.IO.Directory.Exists(watchDir)) return false;
            try
            {
                if (System.IO.Directory.EnumerateFiles(watchDir, "sl.interposer.dll", new System.IO.EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true }).Any())
                    return true;
                return System.IO.Directory.EnumerateFiles(watchDir, "*.*", System.IO.SearchOption.TopDirectoryOnly)
                    .Any(f =>
                    {
                        string ext = System.IO.Path.GetExtension(f);
                        string name = System.IO.Path.GetFileNameWithoutExtension(f);
                        return (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase) ||
                                ext.Equals(".7z", StringComparison.OrdinalIgnoreCase) ||
                                ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)) &&
                               name.Contains("streamline", StringComparison.OrdinalIgnoreCase);
                    });
            }
            catch { return false; }
        }
                static string ReadSafeGpuName()
        {
            try
            {
                using var cls = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
                if (cls is not null)
                {
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        if (sub.Length != 4 || !char.IsDigit(sub[0])) continue;
                        using var card = cls.OpenSubKey(sub);
                        if (card?.GetValue("DriverDesc") is string desc && !string.IsNullOrWhiteSpace(desc) &&
                            !desc.Contains("Basic Display", StringComparison.OrdinalIgnoreCase) &&
                            !desc.Contains("Parsec", StringComparison.OrdinalIgnoreCase))
                            return desc;
                    }
                }
            }
            catch { }
            return string.Empty;
        }
        string gpuRaw = ReadSafeGpuName();
        bool isReflashedMobileChip = System.Text.RegularExpressions.Regex.IsMatch(
            gpuRaw,
            @"\b(6600M|6650M|6700M|6800M|7600M|3060M|3070M|3080M|4050M|4060M|4070M|4080M|4090M)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        bool isLaptopGpu = isReflashedMobileChip ||
                           gpuRaw.Contains("Laptop", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("Mobile", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("Max-Q", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("780M", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("880M", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("890M", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("Iris", StringComparison.OrdinalIgnoreCase) ||
                           gpuRaw.Contains("UHD", StringComparison.OrdinalIgnoreCase);
        bool isGtx = gpuRaw.Contains("GTX 10", StringComparison.OrdinalIgnoreCase) ||
                     gpuRaw.Contains("GTX 16", StringComparison.OrdinalIgnoreCase) ||
                     gpuRaw.Contains("GTX ", StringComparison.OrdinalIgnoreCase);
        bool isAmd = gpuRaw.Contains("Radeon", StringComparison.OrdinalIgnoreCase) ||
                     gpuRaw.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                     gpuRaw.Contains("6600M", StringComparison.OrdinalIgnoreCase);
        bool isIntel = gpuRaw.Contains("Intel", StringComparison.OrdinalIgnoreCase) ||
                       gpuRaw.Contains("Arc ", StringComparison.OrdinalIgnoreCase) ||
                       gpuRaw.Contains("Iris", StringComparison.OrdinalIgnoreCase);
        bool isRtx4050 = !isReflashedMobileChip && (
                         gpuRaw.Contains("RTX 40", StringComparison.OrdinalIgnoreCase) ||
                         gpuRaw.Contains("RTX 50", StringComparison.OrdinalIgnoreCase));
        void RefreshNeedHint()
        {
            string pick = pkgCombo?.SelectedItem?.ToString() ?? string.Empty;
            bool isNone = string.IsNullOrWhiteSpace(pick) ||
                          pick.Contains("Без модификации", StringComparison.OrdinalIgnoreCase) ||
                          pick.Contains("No modification", StringComparison.OrdinalIgnoreCase);

            string exeDir = !string.IsNullOrWhiteSpace(game.ExePath) ? (System.IO.Path.GetDirectoryName(game.ExePath) ?? string.Empty) : string.Empty;
            bool hasDir = exeDir.Length > 0 && System.IO.Directory.Exists(exeDir);
            bool hasStreamline = hasDir && System.IO.Directory.EnumerateFiles(exeDir, "sl.interposer.dll", System.IO.SearchOption.AllDirectories).Any();

           
            if (isNone)
            {
                dlSelectedBtn.Visibility = Visibility.Collapsed;
                dlStreamlineBtn.Visibility = Visibility.Collapsed;
                if (!hasDir)
                    needHint.Text = isEn
                        ? "What you need: specify the game .exe via Alt. launch (.exe) so Voltra can check Streamline files."
                        : "Что нужно: укажите .exe игры через «Альт. запуск (.exe)», чтобы проверить наличие Streamline.";
                else if (hasStreamline)
                    needHint.Text = isEn
                        ? "What you need: Streamline (sl.interposer.dll) is already in the game folder — extra Streamline files are not needed."
                        : "Что нужно: Streamline (sl.interposer.dll) уже есть в папке игры — отдельно докачивать его не нужно.";
                else
                    needHint.Text = isEn
                        ? "What you need: no Streamline found in the game folder. Pick a package above only if you want FrameGen."
                        : "Что нужно: в папке игры нет Streamline. Выбирайте пакет выше только если нужна генерация кадров.";
                return;
            }

            dlSelectedBtn.Visibility = Visibility.Visible;
            bool needsSeparateSl = !isGtx && !isAmd && !isIntel && !hasStreamline && !HasStreamlineInWatchDir() && !pick.Contains("Enabler", StringComparison.OrdinalIgnoreCase); dlStreamlineBtn.Visibility = needsSeparateSl ? Visibility.Visible : Visibility.Collapsed;
            var src = ResolvePackageSource(pick); dlSelectedBtn.Tag = src.Url; dlSelectedBtn.Content = isEn ? $"Download from {src.Platform}" : $"Скачать с {src.Platform}";
            if (pick.Contains("Enabler", StringComparison.OrdinalIgnoreCase))
                needHint.Text = isEn
                    ? "Download DLSS Enabler archive into Downloads — separate Streamline files are not needed."
                    : "Скачайте архив DLSS Enabler в папку наблюдения — отдельные файлы Streamline не требуются.";
            else if (hasStreamline)
                needHint.Text = isEn
                    ? "Streamline is already present in this game: download only this package archive into Downloads."
                    : "В этой игре Streamline уже есть: скачайте только архив выбранного пакета в папку наблюдения.";
            else
                needHint.Text = isEn
                    ? "Streamline is missing in this game: use a bundle that includes Streamline / OptiScaler files."
                    : (HasStreamlineInWatchDir() ? "В игре нет Streamline, но архив/файл Streamline уже найден в папке наблюдения." : "Streamline не найден ни в игре, ни в папке наблюдения — скачайте его кнопкой рядом.");
        }

        dlSelectedBtn.Click += (_, _) =>
        {
            if (dlSelectedBtn.Tag is string url && url.Length > 0)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true });
        };
        if (pkgCombo is not null)
            pkgCombo.SelectionChanged += (_, _) => RefreshNeedHint();
        RefreshNeedHint();
        box.Children.Add(needHint);
        dlRow.Children.Add(dlSelectedBtn);
        dlRow.Children.Add(dlStreamlineBtn);
        box.Children.Add(dlRow);
                string vendorRec = isRtx4050
            ? (isEn ? "GPU profile: NVIDIA RTX 40/50 — native DLSS FG or driver Smooth Motion (OptiScaler optional)." : "Профиль GPU: NVIDIA RTX 40/50 — штатный DLSS FG или Smooth Motion в драйвере (OptiScaler по желанию).")
            : isGtx
                ? (isEn ? "GPU profile: NVIDIA GTX 1000/1600 — no DLSS hardware; use OptiScaler with FSR 3 FG / XeSS (Streamline not required)." : "Профиль GPU: NVIDIA GTX 1000/1600 — аппаратного DLSS нет; используйте OptiScaler с FSR 3 FG / XeSS (Streamline не нужен).")
                : isAmd
                    ? (isEn ? "GPU profile: AMD Radeon — use native FSR 3 FG, driver AFMF, or OptiScaler (FSR 3 FG / XeSS)." : "Профиль GPU: AMD Radeon — штатный FSR 3 FG, драйверный AFMF или OptiScaler (FSR 3 FG / XeSS).")
                    : isIntel
                        ? (isEn ? "GPU profile: Intel Arc / iGPU — use OptiScaler with XeSS / XeFG or FSR 3 FG." : "Профиль GPU: Intel Arc / iGPU — используйте OptiScaler с XeSS / XeFG или FSR 3 FG.")
                        : (isEn ? "GPU profile: NVIDIA RTX 20/30 — use OptiScaler + dlssg-to-fsr3 or DLSS Enabler." : "Профиль GPU: NVIDIA RTX 20/30 — используйте OptiScaler + dlssg-to-fsr3 или DLSS Enabler.");
        if (isReflashedMobileChip) vendorRec += isEn ? " Detected mobile chip on desktop board (e.g. RX 6600M): safe mode enabled, using OptiScaler (FSR 3 FG / XeSS) without Streamline." : " Обнаружен мобильный чип на десктопной плате (например, RX 6600M): включён безопасный режим через OptiScaler (FSR 3 FG / XeSS) без Streamline."; else if (isLaptopGpu)
            vendorRec += isEn
                ? " Laptop: assign the discrete GPU in Windows Graphics settings."
                : " Ноутбук: выберите дискретную видеокарту в параметрах графики Windows.";

        fgGuideV2.Text = vendorRec + "\n" + (isEn
            ? "1. Pick a package above (GTX 1000/1600, AMD, Intel: OptiScaler with FSR 3 FG / XeSS; RTX 20/30: OptiScaler + dlssg-to-fsr3 or DLSS Enabler; RTX 40/50: native DLSS FG).\n2. Drop the .zip/.7z/.rar archive into the watch folder above — Voltra picks up the latest file automatically.\n3. Launch the game from Voltra: files apply for one session only with *.gb_bak backup.\n4. On exit, Voltra removes added files and restores backups.\nNote: do not use DLL-proxy mods in online games with anti-cheat."
            : "1. Выберите пакет выше (GTX 1000/1600, AMD, Intel: OptiScaler с FSR 3 FG / XeSS; RTX 20/30: OptiScaler + dlssg-to-fsr3 или DLSS Enabler; RTX 40/50: штатный DLSS FG).\n2. Положите архив .zip/.7z/.rar в папку наблюдения выше — Voltra подхватит свежий файл автоматически.\n3. Запустите игру из Voltra: файлы подключатся на одну сессию с резервом *.gb_bak.\n4. После выхода Voltra удалит добавленные файлы и вернёт резерв.\nНюанс: не ставьте моды подмены DLL в сетевые игры с античитом.");
                TextBlock modNoteTxt = new()
        {
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 4),
            LineHeight = 17
        };
        modNoteTxt.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");

        string BuildModExplanation(string pick)
        {
            if (string.IsNullOrWhiteSpace(pick) ||
                pick.Contains("Без модификации", StringComparison.OrdinalIgnoreCase) ||
                pick.Contains("No modification", StringComparison.OrdinalIgnoreCase))
                return isEn
                    ? "Mod info: no frame generation package selected — the game uses its built-in pipeline only."
                    : "О модификации: пакет не выбран — игра работает только на своём штатном рендере.";
            if (pick.Contains("SM86", StringComparison.OrdinalIgnoreCase))
                return isEn
                    ? "Mod info (DLSSG SM86): targets Ampere (RTX 30, SM86) via native DLSS-G path; requires Streamline and FidelityFX/XeSS. Will not run on GTX 1000/1600, AMD, or Intel."
                    : "О модификации (DLSSG SM86): рассчитан на архитектуру Ampere (RTX 30, SM86) и требует Streamline + FidelityFX/XeSS. На GTX 1000/1600, AMD и Intel не запустится.";
            if (pick.Contains("Universal MFG", StringComparison.OrdinalIgnoreCase))
                return isEn
                    ? "Mod info (Universal MFG Unlocker): unlocks multi-frame generation multipliers via proxy DLL (version.dll) on games with an existing FG pipeline."
                    : "О модификации (Universal MFG Unlocker): открывает множители генерации кадров через прокси-DLL (version.dll) в играх, где уже есть конвейер генерации кадров.";
            if (pick.Contains("Enabler", StringComparison.OrdinalIgnoreCase))
                return isEn
                    ? "Mod info (DLSS Enabler): all-in-one wrapper (Nexus Mods) translating DLSS FG calls into FSR 3 FG; separate Streamline download is not required."
                    : "О модификации (DLSS Enabler): готовый пакет (Nexus Mods), переводящий вызовы DLSS FG в FSR 3 FG; отдельно докачивать Streamline не нужно.";
            return isEn
                ? "Mod info (OptiScaler + dlssg-to-fsr3): replaces upscaler and routes frame generation to FSR 3 FG / XeSS across NVIDIA, AMD, and Intel."
                : "О модификации (OptiScaler + dlssg-to-fsr3): подменяет апскейлер и выводит генерацию кадров через FSR 3 FG / XeSS на NVIDIA, AMD и Intel.";
        }

        string BuildGpuTailoredGuide(string pick)
        {
            string model = string.IsNullOrWhiteSpace(gpuRaw) ? (isEn ? "Detected GPU" : "Текущая видеокарта") : gpuRaw.Trim();
            string steps = isEn
                ? "Steps:\n1. Place the .zip/.7z/.rar archive into the watch folder above — Voltra picks up the latest file automatically.\n2. Launch the game from Voltra: files apply for one session with *.gb_bak backup and revert on exit.\n3. Avoid DLL-proxy mods in online games with anti-cheat."
                : "Порядок работы:\n1. Положите архив .zip/.7z/.rar в папку наблюдения выше — Voltra подхватит свежий файл автоматически.\n2. Запустите игру из Voltra: файлы подключатся на одну сессию с резервом *.gb_bak и откатятся после выхода.\n3. Не используйте подмену DLL в сетевых играх с античитом.";

            string spec;
            if (isReflashedMobileChip)
                spec = isEn
                    ? $"GPU: {model} (mobile chip on desktop board). Preferred: OptiScaler with FSR 3 FG / XeSS (or native in-game FSR 3 FG). Avoid desktop-only driver tweaks and SM86; Streamline is not required."
                    : $"Видеокарта: {model} (мобильный чип на десктопной плате). Предпочтительно: OptiScaler с FSR 3 FG / XeSS либо штатный FSR 3 FG в игре. Пакет SM86 не подходит, отдельный Streamline не нужен.";
            else if (isGtx)
                spec = isEn
                    ? $"GPU: {model} (GTX 1000/1600, no Tensor Cores or Optical Flow). Preferred: built-in FSR 3 FG or OptiScaler (FSR 3 FG / XeSS). Do not use DLSSG SM86 or native DLSS FG. Keep base FPS at 45–60+ before enabling FG and watch VRAM usage (e.g. 3/6 GB on GTX 1060); Streamline is not needed."
                    : $"Видеокарта: {model} (серия GTX 1000/1600, нет тензорных ядер и Optical Flow). Предпочтительно: встроенный в игру FSR 3 FG либо OptiScaler (FSR 3 FG / XeSS). Пакеты DLSSG SM86 и нативный DLSS FG здесь не работают. Держите базовые 45–60+ FPS до включения генерации и следите за запасом видеопамяти (особенно на GTX 1060 3/6 ГБ); отдельный Streamline не нужен.";
            else if (isAmd)
                spec = isEn
                    ? $"GPU: {model} (AMD Radeon). Preferred: built-in FSR 3 FG, driver AFMF, or OptiScaler (FSR 3 FG / XeSS). Skip SM86; Streamline is not required."
                    : $"Видеокарта: {model} (AMD Radeon). Предпочтительно: штатный FSR 3 FG в игре, драйверный AFMF или OptiScaler (FSR 3 FG / XeSS). Пакет SM86 не подходит, отдельный Streamline не нужен.";
            else if (isIntel)
                spec = isEn
                    ? $"GPU: {model} (Intel Arc / iGPU). Preferred: OptiScaler with XeSS / XeFG or FSR 3 FG. Skip SM86; Streamline is not required."
                    : $"Видеокарта: {model} (Intel Arc / встроенная графика). Предпочтительно: OptiScaler с XeSS / XeFG или FSR 3 FG. Пакет SM86 не подходит, отдельный Streamline не нужен.";
            else if (isRtx4050)
                spec = isEn
                    ? $"GPU: {model} (RTX 40/50). Preferred: native in-game DLSS FG or driver Smooth Motion; use Universal MFG Unlocker or OptiScaler only when customizing multipliers or upscaler."
                    : $"Видеокарта: {model} (RTX 40/50). Предпочтительно: штатный DLSS FG в игре или Smooth Motion в драйвере; Universal MFG Unlocker и OptiScaler нужны только для тонкой настройки множителя или апскейлера.";
            else
                spec = isEn
                    ? $"GPU: {model} (RTX 20/30). Preferred: OptiScaler + dlssg-to-fsr3 or DLSS Enabler (or DLSSG SM86 on RTX 30 when Streamline + FidelityFX/XeSS are present)."
                    : $"Видеокарта: {model} (RTX 20/30). Предпочтительно: OptiScaler + dlssg-to-fsr3 или DLSS Enabler (на RTX 30 также подходит DLSSG SM86 при наличии Streamline и FidelityFX/XeSS).";

            if (isLaptopGpu && !isReflashedMobileChip)
                spec += isEn
                    ? " Laptop note: assign the discrete GPU to the game in Windows Graphics settings."
                    : " Нюанс для ноутбука: назначьте дискретную видеокарту игре в параметрах графики Windows.";

            return spec + "\n" + steps;
        }

        void RefreshModAndGpuText()
        {
            string curPick = pkgCombo?.SelectedItem?.ToString() ?? string.Empty;
            modNoteTxt.Text = BuildModExplanation(curPick);
            fgGuideV2.Text = BuildGpuTailoredGuide(curPick);
        }
        if (pkgCombo is not null)
            pkgCombo.SelectionChanged += (_, _) => RefreshModAndGpuText();
        RefreshModAndGpuText();
        box.Children.Add(modNoteTxt);
        box.Children.Add(fgGuideV2);
        return box;
    }
}
