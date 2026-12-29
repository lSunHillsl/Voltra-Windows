using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Voltra.Core;

namespace Voltra.UI.Views;

public static class PowerSectionView
{
    public static FrameworkElement Build(VoltraSettings settings, bool isEn, Action markDraftDirty)
    {
        GpuIdentity[] gpus = GpuDetector.DetectAll();
        GpuIdentity? primaryGpu = gpus.Length != 0 ? gpus[0] : null;
        IGpuProvider? provider = primaryGpu is not null ? GpuDetector.SelectProvider(primaryGpu) : null;
        GpuPowerRange? range = primaryGpu is not null && provider is not null
            ? provider.TryReadPowerRange(primaryGpu)
            : null;

        StackPanel outerWrap = new();
        Border host = new()
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(20, 16, 20, 12),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        host.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
        host.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");

        bool ignoreExternalOnce = false;
        void RenderContent()
        {
            PowerBarrierState barrier = PowerGuardHelper.Inspect(settings, primaryGpu);
            string[] extMods = PowerLimitsController.DetectExternalPowerModifications(settings, isEn);

            if (barrier.NeedsDisclaimer)
            {
                StackPanel disc = new() { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 680 };
                TextBlock dTitle = new()
                {
                    Text = isEn ? "Power & voltage safety notice" : "Предупреждение раздела питания и лимитов",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 12),
                    TextWrapping = TextWrapping.Wrap
                };
                dTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
                TextBlock dBody = new()
                {
                    Text = isEn
                        ? "Voltra never installs kernel (Ring0) drivers and never edits GPU voltage curves directly. Only official driver power limits (nvidia-smi) and Windows CPU ceiling (powercfg) are used. If external tuning utilities are active or limits were changed outside Voltra, combining settings may cause instability or driver resets (TDR 4101)."
                        : "Voltra не устанавливает драйверы ядра (Ring0) и не меняет кривую напряжения ГП напрямую. Используются только штатный лимит мощности драйвера (nvidia-smi) и потолок состояния ЦП Windows (powercfg). Если на ПК уже работают сторонние утилиты тюнинга или лимиты менялись вне программы, наложение настроек может вызвать сброс видеодрайвера (TDR 4101).",
                    FontSize = 13.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 18)
                };
                dBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
                Button acceptBtn = new()
                {
                    Content = isEn ? "I understand, continue" : "Понятно, перейти к разделу",
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                acceptBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
                acceptBtn.Click += (_, _) =>
                {
                    settings.PowerDisclaimerAccepted = true;
                    JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                    RenderContent();
                };
                disc.Children.Add(dTitle);
                disc.Children.Add(dBody);
                disc.Children.Add(acceptBtn);
                host.Child = disc;
                return;
            }

            if (!ignoreExternalOnce && (barrier.ActiveExternalTools.Length != 0 || extMods.Length != 0))
            {
                StackPanel warn = new() { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 700 };
                TextBlock wTitle = new()
                {
                    Text = isEn ? "External CPU / GPU power or clock changes detected" : "Обнаружены внешние изменения питания или частот ЦП / ГП",
                    FontSize = 19,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 12),
                    TextWrapping = TextWrapping.Wrap
                };
                wTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
                warn.Children.Add(wTitle);

                foreach (string tool in barrier.ActiveExternalTools)
                {
                    TextBlock line = new() { Text = (isEn ? "• Active utility: " : "• Запущена сторонняя утилита: ") + tool, FontSize = 13, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap };
                    line.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
                    warn.Children.Add(line);
                }
                foreach (string mod in extMods)
                {
                    TextBlock line = new() { Text = "• " + mod, FontSize = 13, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap };
                    line.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
                    warn.Children.Add(line);
                }

                StackPanel actions = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
                TextBlock nvHint = new()
                {
                    Text = isEn
                        ? "Manual limits set via nvidia-smi can be reset with the button below. Changes made inside NVIDIA App (clocks, voltage, power slider) must be restored manually with the Restore button in NVIDIA App, then click Recheck."
                        : "Лимиты, заданные вручную через nvidia-smi, сбрасываются кнопкой ниже. Если настройки менялись в NVIDIA App (частоты, напряжение, ползунок мощности), нажмите «Восстановить» в самом NVIDIA App и затем «Проверить повторно».",
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                nvHint.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
                warn.Children.Add(nvHint);

                Button resetExtBtn = new() { Content = isEn ? "Reset power limit (nvidia-smi)" : "Сбросить лимит мощности (nvidia-smi)", Margin = new Thickness(0, 0, 8, 0) };
            bool nvAppRunning = false && (System.Diagnostics.Process.GetProcessesByName("NVIDIA App").Length > 0 ||
                                System.Diagnostics.Process.GetProcessesByName("NVIDIA Overlay").Length > 0);
            bool hasClockOffset = extMods.Any(m =>
                m.Contains("GPU clock offset", StringComparison.OrdinalIgnoreCase) ||
                m.Contains("смещение частот ГП", StringComparison.OrdinalIgnoreCase));
            bool hasPowerLimitMod = !nvAppRunning && extMods.Any(m =>
                !m.Contains("GPU clock offset", StringComparison.OrdinalIgnoreCase) &&
                !m.Contains("смещение частот ГП", StringComparison.OrdinalIgnoreCase));
            resetExtBtn.Visibility = hasPowerLimitMod ? Visibility.Visible : Visibility.Collapsed;
            nvHint.Text = (nvAppRunning || hasClockOffset, hasPowerLimitMod) switch
            {
                (true, false) => isEn
                    ? "NVIDIA App is active or GPU clock/voltage tuning was changed inside it — nvidia-smi cannot permanently reset those limits. Open NVIDIA App -> System -> Performance, click Restore, then click Recheck."
                    : "Активен NVIDIA App или в нём изменены лимиты питания, частот или напряжения — кнопка nvidia-smi не сбросит профиль NVIDIA App. Откройте NVIDIA App → «Система» → «Производительность», нажмите «Восстановить», затем «Проверить повторно».",
                (true, true) => isEn
                    ? "Use the button below to reset the power cap set via nvidia-smi. Changes made inside NVIDIA App must be restored manually in NVIDIA App, then click Recheck."
                    : "Лимит мощности, заданный через nvidia-smi, сбрасывается кнопкой ниже. Изменения из NVIDIA App нужно вернуть вручную кнопкой «Восстановить» в самом NVIDIA App, затем нажать «Проверить повторно».",
                _ => isEn
                    ? "Power cap was changed via nvidia-smi — click the button below to restore the factory limit, then click Recheck."
                    : "Лимит мощности изменён через nvidia-smi — нажмите кнопку ниже для возврата заводского значения, затем «Проверить повторно»."
            };
                resetExtBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
                resetExtBtn.Click += (_, _) =>
                {
                    PowerLimitsController.ResetToFactory(primaryGpu);
                    settings.GpuPowerLimitPercent = 100;
                    settings.CpuMaxStatePercent = 100;
                    JsonStore.WriteAtomic(StoragePaths.ConfigFile, settings);
                    ignoreExternalOnce = true;
                    RenderContent();
                };
                Button keepBtn = new() { Content = isEn ? "Continue without changes" : "Продолжить без изменений", Margin = new Thickness(0, 0, 8, 0) };
                keepBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPillButton");
                keepBtn.Click += (_, _) => { ignoreExternalOnce = true; RenderContent(); };
                Button retryBtn = new() { Content = isEn ? "Recheck" : "Проверить повторно" };
                retryBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPillButton");
                retryBtn.Click += (_, _) => RenderContent();

                actions.Children.Add(resetExtBtn);
                actions.Children.Add(keepBtn);
                actions.Children.Add(retryBtn);
                warn.Children.Add(actions);
                host.Child = warn;
                return;
            }

            StackPanel stack = new();
        DockPanel headerRow = new() { LastChildFill = false, Margin = new Thickness(0, 0, 0, 10) };

        StackPanel titleGroup = new() { Orientation = System.Windows.Controls.Orientation.Horizontal };
        titleGroup.Children.Add(UiIcons.Tinted("nav_power_bolt.png", 17, "BrushAccent", new Thickness(0, 0, 8, 0)));
        TextBlock titleBlock = new()
        {
            Text = isEn ? "Power & clock limits (CPU / GPU)" : "Лимиты питания и частот (ЦП / ГП)",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
        titleGroup.Children.Add(titleBlock);
        headerRow.Children.Add(titleGroup);

        System.Windows.Controls.Button recheckBtn = new()
        {
            Content = new System.Windows.Controls.Image
            {
                Source = new BitmapImage(new Uri("pack://application:,,,/Assets/nav_refresh.png")),
                Width = 15,
                Height = 15
            },
            Width = 34,
            Padding = new Thickness(4),
            ToolTip = isEn ? "Recheck external tuning tools" : "Проверить повторно"
        };
        DockPanel.SetDock(recheckBtn, Dock.Right);
        headerRow.Children.Add(recheckBtn);
        stack.Children.Add(headerRow);

        TextBlock externalNote = new()
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        };
        externalNote.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        void RefreshTools()
        {
            string[] tools = PowerLimitsController.DetectExternalTuningTools();
            externalNote.Text = tools.Length == 0
                ? (isEn ? "External tuning utilities: none active" : "Сторонние утилиты питания: не обнаружены")
                : (isEn ? $"Active external tools: {string.Join(", ", tools)}" : $"Обнаружены сторонние утилиты: {string.Join(", ", tools)}");
        }
        recheckBtn.Click += (_, _) => RefreshTools();
        RefreshTools();
        stack.Children.Add(externalNote);
        TextBlock hintLine = new()
        {
            Text = PowerLimitsController.GetIdleHint(isEn),
            Height = 36,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12,
            Margin = new Thickness(0, 4, 0, 0)
        };
        hintLine.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");

        string FormatGpuLabel(double pct)
        {
            if (range is null)
                return $"{pct:0.#}%";
            double estW = Math.Round(range.DefaultWatts * (pct / 100.0));
            return isEn ? $"{pct:0.#}% (~{estW:0} W)" : $"{pct:0.#}% (~{estW:0} Вт)";
        }

        StackPanel presetRow = new()
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };
        string[] presetNames = isEn
            ? ["Stock mode", "Mild drop", "Quiet mode"]
            : ["Штатный режим", "Мягкое снижение", "Тихий режим"];
        double[] presetGpu = [100.0, 92.5, 85.0];
        int[] presetCpu = [100, 96, 92];
        System.Windows.Controls.Button[] presetBtns = new System.Windows.Controls.Button[3];

        Slider gpuSlider = new()
        {
            Minimum = 50,
            Maximum = 100,
            TickFrequency = PowerLimitsController.GpuStepPercent,
            IsSnapToTickEnabled = true,
            Width = 210,
            Value = PowerLimitsController.SnapGpuPercent(settings.GpuPowerLimitPercent)
        };
        TextBlock gpuVal = new()
        {
            Text = FormatGpuLabel(gpuSlider.Value),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        gpuVal.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");

        Slider cpuSlider = new()
        {
            Minimum = PowerLimitsController.CpuMinPercent,
            Maximum = PowerLimitsController.CpuMaxPercent,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            Width = 210,
            Value = Math.Clamp(settings.CpuMaxStatePercent, PowerLimitsController.CpuMinPercent, PowerLimitsController.CpuMaxPercent)
        };
        TextBlock cpuVal = new()
        {
            Text = $"{(int)cpuSlider.Value}%",
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        cpuVal.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");

        void PaintPresets()
        {
            for (int i = 0; i != 3; i++)
            {
                bool match = Math.Abs(gpuSlider.Value - presetGpu[i]) == 0.0 && (int)Math.Round(cpuSlider.Value) == presetCpu[i];
                presetBtns[i].SetResourceReference(FrameworkElement.StyleProperty, match ? "VoltraPrimaryButton" : "VoltraPillButton");
            }
        }

        for (int i = 0; i != 3; i++)
        {
            int idx = i;
            System.Windows.Controls.Button pBtn = new()
            {
                Content = presetNames[idx],
                Margin = new Thickness(0, 0, 6, 0)
            };
            pBtn.Click += (_, _) =>
            {
                gpuSlider.Value = presetGpu[idx];
                cpuSlider.Value = presetCpu[idx];
                hintLine.Text = PowerLimitsController.GetGpuHint(presetGpu[idx], isEn);
                PaintPresets();
                markDraftDirty();
            };
            presetBtns[idx] = pBtn;
            presetRow.Children.Add(pBtn);
        }
        PaintPresets();
        stack.Children.Add(presetRow);

        StackPanel gpuRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        TextBlock gpuLbl = new() { Text = isEn ? "GPU power limit:" : "Лимит мощности ГП:", Width = 175, VerticalAlignment = VerticalAlignment.Center };
        gpuLbl.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        gpuSlider.ValueChanged += (_, e) =>
        {
            double snapped = PowerLimitsController.SnapGpuPercent(e.NewValue);
            settings.GpuPowerLimitPercent = (int)Math.Round(snapped);
            gpuVal.Text = FormatGpuLabel(snapped);
            hintLine.Text = PowerLimitsController.GetGpuHint(snapped, isEn);
            PaintPresets();
            markDraftDirty();
        };
        gpuSlider.MouseEnter += (_, _) => hintLine.Text = PowerLimitsController.GetGpuHint(gpuSlider.Value, isEn);
        gpuSlider.GotFocus += (_, _) => hintLine.Text = PowerLimitsController.GetGpuHint(gpuSlider.Value, isEn);
        gpuRow.Children.Add(gpuLbl);
        gpuRow.Children.Add(gpuSlider);
        gpuRow.Children.Add(gpuVal);
        stack.Children.Add(gpuRow);

        StackPanel cpuRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        TextBlock cpuLbl = new() { Text = isEn ? "CPU max state:" : "Потолок состояния ЦП:", Width = 175, VerticalAlignment = VerticalAlignment.Center };
        cpuLbl.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        cpuSlider.ValueChanged += (_, e) =>
        {
            int val = Math.Clamp((int)Math.Round(e.NewValue), PowerLimitsController.CpuMinPercent, PowerLimitsController.CpuMaxPercent);
            settings.CpuMaxStatePercent = val;
            cpuVal.Text = $"{val}%";
            PaintPresets();
            markDraftDirty();
        };
        cpuRow.Children.Add(cpuLbl);
        cpuRow.Children.Add(cpuSlider);
        cpuRow.Children.Add(cpuVal);
        stack.Children.Add(cpuRow);

        StackPanel delayRow = new() { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        string delayTip = isEn
            ? "Waits N seconds after the game process appears before applying power limits, so the engine and driver finish initializing cleanly."
            : "Пауза после запуска игры перед применением лимитов питания, чтобы движок и видеодрайвер успели спокойно инициализироваться без сбоя.";
        TextBlock delayLbl = new() { Text = isEn ? "Start delay:" : "Задержка старта:", Width = 175, VerticalAlignment = VerticalAlignment.Center, ToolTip = delayTip };
        delayLbl.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        Slider delaySlider = new()
        {
            Minimum = PowerLimitsController.DelayMinSeconds,
            Maximum = PowerLimitsController.DelayMaxSeconds,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            Width = 210,
            Value = Math.Clamp(settings.PowerApplyDelaySeconds, PowerLimitsController.DelayMinSeconds, PowerLimitsController.DelayMaxSeconds)
        };
        TextBlock delayVal = new()
        {
            Text = isEn ? $"{(int)delaySlider.Value} s" : $"{(int)delaySlider.Value} сек",
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        delayVal.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
        delaySlider.ValueChanged += (_, e) =>
        {
            int sec = Math.Clamp((int)Math.Round(e.NewValue), PowerLimitsController.DelayMinSeconds, PowerLimitsController.DelayMaxSeconds);
            settings.PowerApplyDelaySeconds = sec;
            delayVal.Text = isEn ? $"{sec} s" : $"{sec} сек";
            markDraftDirty();
        };
        delaySlider.ToolTip = delayTip;
        delayLbl.MouseEnter += (_, _) => hintLine.Text = delayTip;
        delaySlider.MouseEnter += (_, _) => hintLine.Text = delayTip;
        delaySlider.GotFocus += (_, _) => hintLine.Text = delayTip;
        string gpuTip = isEn
            ? "Adjusts only the stock driver power cap (nvidia-smi -pl) without editing voltage curves; 100% keeps factory wattage."
            : "Меняет только штатный лимит мощности видеодрайвера (nvidia-smi -pl) без правки напряжения; 100% оставляет заводской потолок.";
        string cpuTip = isEn
            ? "Caps peak Windows processor state (PROCTHROTTLEMAX) during a game session to reduce heat spikes; restores 100% on exit."
            : "Ограничивает верхний порог работы процессора в Windows (PROCTHROTTLEMAX) на время игры для снижения нагрева; после выхода возвращает 100%.";
        gpuLbl.ToolTip = gpuTip;
        gpuSlider.ToolTip = gpuTip;
        gpuLbl.MouseEnter += (_, _) => hintLine.Text = gpuTip;
        gpuSlider.MouseEnter += (_, _) => hintLine.Text = gpuTip;
        gpuSlider.GotFocus += (_, _) => hintLine.Text = gpuTip;
        cpuLbl.ToolTip = cpuTip;
        cpuSlider.ToolTip = cpuTip;
        cpuLbl.MouseEnter += (_, _) => hintLine.Text = cpuTip;
        cpuSlider.MouseEnter += (_, _) => hintLine.Text = cpuTip;
        cpuSlider.GotFocus += (_, _) => hintLine.Text = cpuTip;
        delayRow.Children.Add(delayLbl);
        delayRow.Children.Add(delaySlider);
        delayRow.Children.Add(delayVal);
        stack.Children.Add(delayRow);

        System.Windows.Controls.Button resetBtn = new()
        {
            Content = isEn ? "Reset to factory limits" : "Вернуть заводские лимиты",
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left
        };
        resetBtn.Click += (_, _) =>
        {
            PowerLimitsController.ResetToFactory(primaryGpu);
            settings.GpuPowerLimitPercent = 100;
            settings.CpuMaxStatePercent = 100;
            gpuSlider.Value = 100;
            cpuSlider.Value = 100;
            hintLine.Text = PowerLimitsController.GetIdleHint(isEn);
            PaintPresets();
        };
        stack.Children.Add(resetBtn);
        stack.Children.Add(hintLine);

            Border pwrHelpCard = new()
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                CornerRadius = new CornerRadius(0),
                Padding = new Thickness(0, 10, 0, 0),
                Margin = new Thickness(0, 4, 0, 0)
            };
            pwrHelpCard.Background = System.Windows.Media.Brushes.Transparent;
            pwrHelpCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            StackPanel pwrHelpStack = new();
            TextBlock pwrHelpTitle = new()
            {
                Text = isEn ? "Guide" : "Справка",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            };
            pwrHelpTitle.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
            TextBlock pwrHelpBody = new()
            {
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 15.5,
                Text = isEn
                    ? "• GPU power limit: adjusts only the stock driver power cap (nvidia-smi -pl) without editing voltage curves or loading Ring0 drivers. Locked automatically on mobile and adapted laptop GPUs.\n• CPU max state: limits peak Windows processor state (powercfg PROCTHROTTLEMAX) during a session and restores 100% on exit.\n• Start delay: waits N seconds after the game process appears so the engine and GPU driver finish initializing before limits apply.\n• External changes: limits set via nvidia-smi can be reset right here; changes made inside NVIDIA App (clocks, voltage, slider) are restored with the Restore button in NVIDIA App."
                    : "• Лимит мощности ГП: меняет только штатный потолок питания драйвера (nvidia-smi -pl) без правки кривой напряжения и без Ring0-драйверов. На ноутбуках и перепаянных мобильных чипах блокируется автоматически.\n• Потолок состояния ЦП: задаёт верхний предел работы процессора в Windows (powercfg PROCTHROTTLEMAX) на время игры и возвращает 100% после выхода.\n• Задержка старта: пауза после появления процесса игры перед применением лимитов, чтобы движок и видеодрайвер спокойно запустились.\n• Внешние изменения: лимит из nvidia-smi сбрасывается кнопкой в предупреждении, а разгон частот, напряжения и ползунок мощности в NVIDIA App возвращаются кнопкой «Восстановить» в самом NVIDIA App."
            };
            pwrHelpBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextMuted");
            StackPanel pwrHelpHdr = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            pwrHelpHdr.Children.Add(UiIcons.Tinted("nav_help.png", 13, "BrushAccent", new Thickness(0, 0, 7, 0)));
            pwrHelpTitle.Margin = new Thickness(0);
            pwrHelpHdr.Children.Add(pwrHelpTitle);
            pwrHelpStack.Children.Add(pwrHelpHdr);
            pwrHelpStack.Children.Add(pwrHelpBody);
            pwrHelpCard.Child = pwrHelpStack;
            host.Child = stack;
            pwrHelpCard.Margin = new Thickness(0, 4, 0, 0);
            pwrHelpCard.Padding = new Thickness(18, 8, 18, 10);
            pwrHelpCard.CornerRadius = new CornerRadius(10);
            pwrHelpCard.BorderThickness = new Thickness(1);
            pwrHelpCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
            outerWrap.Children.Add(pwrHelpCard);
        }

        outerWrap.Children.Add(host);
        RenderContent();
                        if (PowerLimitsController.DetectExternalPowerModifications(settings, isEn).Length == 0)
        {
            string discText = isEn
                ? "Voltra.exe is provided as-is without warranty of compatibility with specific hardware, driver versions, or game updates.\n\nPower and clock limits (CPU / GPU)\n• Voltage curves are never modified and kernel (Ring0) drivers are not used.\n• Only the official GPU driver power limit (when supported) and the Windows maximum processor state (powercfg) are adjusted.\n• On mobile or shunt-modded GPUs, power limit control is blocked automatically to avoid power-table faults."
                : "Программа Voltra.exe предоставляется «как есть», без гарантий совместимости с конкретной конфигурацией ПК, версией драйвера или обновлением игры.\n\nЛимиты питания и частот (ЦП / ГП)\n• Кривая напряжения не изменяется, драйверы уровня ядра (Ring0) не используются.\n• Меняются только штатный лимит мощности ГП (если его поддерживает драйвер) и потолок максимального состояния процессора Windows (powercfg).\n• На мобильных и перепаянных видеокартах управление лимитами мощности автоматически блокируется во избежание сбоев таблиц питания.";

            UIElement[] existingItems = [.. outerWrap.Children.Cast<UIElement>()];
            foreach (UIElement item in existingItems)
                item.Visibility = Visibility.Collapsed;
            var extraRefreshBtns = new System.Collections.Generic.List<UIElement>();

            StackPanel gateHost = new() { HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch };

            StackPanel discStack = new() { HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch };
            TextBlock discHdr = new()
            {
                Text = isEn ? "Disclaimer" : "Отказ от ответственности",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, 10)
            };
            discHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
            discStack.Children.Add(discHdr);

            TextBlock discBody = new()
            {
                Text = discText,
                FontSize = 12.5,
                LineHeight = 18,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Left,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                Margin = new Thickness(76, 0, 76, 0)
            };
            discBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            discStack.Children.Add(discBody);

            Border discCard = new()
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(20, 16, 20, 16),
                Margin = new Thickness(0, 0, 0, 10),
                Child = discStack
            };
            discCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
            discCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            gateHost.Children.Add(discCard);

            StackPanel riskStack = new() { HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch };
            TextBlock riskHdr = new()
            {
                Text = isEn ? "Reset third-party tools and risks" : "Сброс сторонних утилит и возможные риски",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, 8)
            };
            riskHdr.SetResourceReference(TextBlock.ForegroundProperty, "BrushAccent");
            riskStack.Children.Add(riskHdr);

            TextBlock riskBody = new()
            {
                Text = isEn
                    ? "Before changing limits here, manually restore factory defaults in third-party tuning tools (NVIDIA App, MSI Afterburner, AMD Adrenalin, Ryzen Master, Intel XTU).\n• Overlapping profiles overwrite the power cap on the fly on top of active clock or voltage offsets.\n• This can cause unstable clocks, frame-time spikes, black screens, driver resets (TDR Event ID 4101), or game crashes."
                    : "Перед настройкой лимитов в этом разделе вручную верните заводские значения в сторонних утилитах (NVIDIA App, MSI Afterburner, AMD Adrenalin, Ryzen Master, Intel XTU).\n• Наложение профилей перезаписывает лимит мощности на лету поверх уже заданных смещений частот и напряжения.\n• Это может привести к нестабильным частотам, провалам времени кадра, чёрному экрану, сбросу видеодрайвера (TDR Event ID 4101) или вылету игры.",
                FontSize = 12,
                LineHeight = 17.5,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Left,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                Margin = new Thickness(76, 0, 76, 0)
            };
            riskBody.SetResourceReference(TextBlock.ForegroundProperty, "BrushTextPrimary");
            riskStack.Children.Add(riskBody);

            Border riskCard = new()
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(20, 14, 20, 14),
                Margin = new Thickness(0, 0, 0, 14),
                Child = riskStack
            };
            riskCard.SetResourceReference(Border.BackgroundProperty, "BrushSurfaceBg");
            riskCard.SetResourceReference(Border.BorderBrushProperty, "BrushBorder");
            gateHost.Children.Add(riskCard);

            Grid btns = new() { HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
            btns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            btns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            System.Windows.Controls.Button acceptBtn = new() { Content = isEn ? "Accept" : "Принимаю", Width = 140, MinWidth = 140, Margin = new Thickness(0, 0, 6, 0) };
            acceptBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraPrimaryButton");
            System.Windows.Controls.Button declineBtn = new() { Content = isEn ? "Decline" : "Отказываюсь", Width = 140, MinWidth = 140, Margin = new Thickness(6, 0, 0, 0) };
            declineBtn.SetResourceReference(FrameworkElement.StyleProperty, "VoltraButton");
            Grid.SetColumn(acceptBtn, 0);
            Grid.SetColumn(declineBtn, 1);
            btns.Children.Add(acceptBtn);
            btns.Children.Add(declineBtn);
            gateHost.Children.Add(btns);

            acceptBtn.Click += (_, _) =>
            {
                gateHost.Visibility = Visibility.Collapsed;
                foreach (UIElement item in existingItems)
                    item.Visibility = Visibility.Visible;
            };
            declineBtn.Click += (_, _) =>
            {
                if (System.Windows.Application.Current?.MainWindow?.FindName("RailNav0") is System.Windows.Controls.Button homeBtn)
                    homeBtn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            };
            outerWrap.Children.Add(gateHost);
        }
        return outerWrap;
    }
}