using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Voltra.Core;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Clipboard = System.Windows.Clipboard;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;

namespace Voltra.UI;

public sealed class GuideWindow : Window
{
    private sealed record GuideTopic(
        string TitleRu,
        string TitleEn,
        string SimpleRu,
        string SimpleEn,
        string TechRu,
        string TechEn);

    private static readonly GuideTopic[] Topics =
    [
        new(
            "Автоперехват",
            "Auto-attach",
            "Voltra ждёт появления реального PID процесса игры, только после этого включает приоритет и таймер и возвращает настройки после выхода. Переключатель автоподхвата отделён от автозапуска с Windows.",
            "Voltra detects a game started from a launcher and restores settings on exit.",
            "Снимок пишется в ActiveSession.lock атомарно через временный файл .tmp.",
            "Session state is saved atomically to ActiveSession.lock via a .tmp file."),
        new(
            "VPN и DPI",
            "VPN & DPI",
            "Активные туннели и обходы не закрываются и не ограничиваются во время игры.",
            "Active tunnels and bypass tools stay untouched and unthrottled during play.",
            "Процессы из ProtectedApps.ActiveTunnelProcesses исключены из правил ограничения.",
            "Processes in ProtectedApps.ActiveTunnelProcesses are excluded from throttling."),
        new(
            "Генерация кадров",
            "Frame Generation",
            "Архив (.zip / .7z / .rar) подхватывается из папки наблюдения автоматически на одну сессию с резервом *.gb_bak и отдельным манифестом ModOverlay.lock.",
            "Archive (.zip / .7z / .rar) is picked up from the watch folder automatically for one session with *.gb_bak backup and separate ModOverlay.lock manifest.",
            "Для сетевых игр с античитом подмена DLL заблокирована; подсказки подстраиваются под RTX 40/50, RTX 20/30, GTX 1000/1600, AMD Radeon, Intel Arc / iGPU, ноутбуки и мобильные чипы на десктопных платах (например, RX 6600M).",
            "DLL-proxy mods are blocked for online anti-cheat games; hints adapt to RTX 40/50, RTX 20/30, GTX 1000/1600, AMD Radeon, Intel Arc / iGPU, laptops, and mobile chips on desktop boards (e.g. RX 6600M)."),
        new(
            "Обновления",
            "Updates",
            "Проверка новых версий идёт через GitHub Releases на старте (с выбором «Обновить» или «Позже») и вручную в настройках.",
            "Checks GitHub Releases on startup (Update or Later) and manually in Settings.",
            "При согласии новый Voltra.exe скачивается во временный файл, заменяет текущий после закрытия процесса и запускается автоматически.",
            "When confirmed, the new Voltra.exe is downloaded to a temporary file, replaces the current binary after exit, and relaunches automatically."),
        
        new(
            "Кэш шейдеров",
            "Shader cache",
            "При превышении выбранного порога удаляются только старые файлы кэша драйвера.",
            "Only older driver cache files are removed when the chosen limit is exceeded.",
            "Порог 4–30 ГБ с шагом 2 ГБ; чистятся файлы старше 3 дней до 85% порога.",
            "Threshold 4–30 GB (2 GB step); files older than 3 days trim down to 85%."),
        new(
            "Питание и частоты",
            "Power & clocks",
            "Меняются только штатный лимит мощности ГП и потолок ЦП Windows; на ноутбуках ГП заблокирован.",
            "Only stock GPU power limit and Windows CPU cap are used; mobile GPUs stay locked.",
            "nvidia-smi -pl и powercfg PROCTHROTTLEMAX; при TDR Event ID 4101 выполняется сброс.",
            "nvidia-smi -pl and powercfg PROCTHROTTLEMAX; resets to stock on TDR Event ID 4101."),
        new(
            "Замеры FPS",
            "FPS logs",
            "После выхода подхватывается свежий файл замера, если он записан во время сессии.",
            "A fresh capture file recorded during the session is attached on exit.",
            "Поддерживаются CapFrameX, Intel PresentMon, MSI Afterburner / RTSS (.hml) и Fraps.",
            "Supports CapFrameX, Intel PresentMon, MSI Afterburner / RTSS (.hml) and Fraps."),
        new(
            "Папки Logs и Mods",
            "Logs & Mods folders",
            "Папки в Документах не создаются сами при запуске — только по нажатию кнопки.",
            "Folders inside Documents are created only when you click their buttons.",
            "StoragePaths.ConnectUserDataFolder создаёт каталог по запросу без фоновой записи.",
            "StoragePaths.ConnectUserDataFolder creates the folder on demand only.")
    ];

    // Окно встроенного справочника по 7 темам с простым и техническим режимом.
    // Открывает справочник и при передаче индекса сразу выделяет нужную тему.
    public GuideWindow(ThemePalette palette, bool isEn, int focusTopicIndex = -1)
    {
        Title = isEn ? "Voltra v0.2.0 — Guide" : "Voltra v0.2.0 — Справочник";
        Width = 520;
        Height = 430;
        ResizeMode = ResizeMode.NoResize; WindowStyle = WindowStyle.None; BorderThickness = new Thickness(1); MouseLeftButtonDown += (_, ev) => { if (ev.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove(); }; KeyDown += (_, ke) => { if (ke.Key == System.Windows.Input.Key.Escape) Close(); }; /* Закрытие окна по Escape. */ /* Безрамочное окно с перетаскиванием мышью. */
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ToBrush(palette.WindowBackgroundHex);
        Foreground = ToBrush(palette.TextPrimaryHex);

        var accent = ToBrush(palette.AccentHex);
        var card = ToBrush(palette.SurfaceHex);
        var primary = ToBrush(palette.TextPrimaryHex);
        var muted = ToBrush(palette.TextMutedHex);

        bool techMode = false;
        var root = new DockPanel { Margin = new Thickness(18) };

        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 10) };
        var title = new TextBlock
        {
            Text = isEn ? "Quick guide" : "Справочник",
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = accent,
            VerticalAlignment = VerticalAlignment.Center
        };
        header.Children.Add(title);

        var modeBtn = new Button { Padding = new Thickness(10, 4, 10, 4) };
        DockPanel.SetDock(modeBtn, Dock.Right);
        header.Children.Add(modeBtn);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var closeBtn = new Button
        {
            Content = isEn ? "Close" : "Закрыть",
            MinWidth = 92,
            Padding = new Thickness(12, 6, 12, 6),
            Background = accent,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0)
        };
        closeBtn.Click += (_, _) => Close();
        footer.Children.Add(closeBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var body = new StackPanel();

        // Перерисовывает список из 7 тем под выбранный режим описания.
        void Render()
        {
            body.Children.Clear();
            modeBtn.Content = techMode
                ? (isEn ? "Simple" : "Просто")
                : (isEn ? "Technical" : "Технически");

            for (int ti = 0; ti < Topics.Length; ti++)
            {
                body.Children.Add(new TextBlock
                {
                    Text = isEn ? Topics[ti].TitleEn : Topics[ti].TitleRu,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ti == focusTopicIndex ? accent : primary,
                    Margin = new Thickness(0, 0, 0, 2)
                });
                string desc = techMode
                    ? (isEn ? Topics[ti].TechEn : Topics[ti].TechRu)
                    : (isEn ? Topics[ti].SimpleEn : Topics[ti].SimpleRu);
                body.Children.Add(new TextBlock
                {
                    Text = desc,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = muted,
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 0, 10)
                });
            }
        }

        modeBtn.Click += (_, _) =>
        {
            techMode = !techMode;
            Render();
        };
        Render();

        root.Children.Add(new Border
        {
            Background = card,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14),
            Child = new ScrollViewer
            {
                Content = body,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            }
        });
        Content = root;
    }

    // Преобразует hex-код цвета из палитры в кисть WPF.
    private static SolidColorBrush ToBrush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));
}
