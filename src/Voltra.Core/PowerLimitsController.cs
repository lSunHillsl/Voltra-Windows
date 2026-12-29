using System.Collections;
using System.Diagnostics;

namespace Voltra.Core;

public sealed record PowerApplyOutcome(bool Ok, string Detail);

public static class PowerLimitsController
{
    public const double GpuStepPercent = 2.5;
    public const int CpuMinPercent = 85;
    public const int CpuMaxPercent = 100;
    public const int DelayMinSeconds = 0;
    public const int DelayMaxSeconds = 15;

    private static readonly string PowerCfgPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.System),
        "powercfg.exe");

    private static readonly string[] ExternalTuningProcesses =
    [
        "MSIAfterburner",
        "PrecisionX_x64",
        "PrecisionX1",
        "GPUTweakII",
        "GPUTweakIII",
        "nvidiaInspector",
        "FireStorm",
        "ThunderMaster",
        "AORUS ENGINE",
        "AMDRyzenMaster",
        "ThrottleStop",
        "PerfTune",
        "XTU",
        "XTUService",
        "PBO2Tuner",
        "RyzenController",
        "UXTU"
    ];

    public static string[] DetectExternalTuningTools()
    {
        ArrayList hits = new();
        foreach (Process proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                foreach (string tool in ExternalTuningProcesses)
                {
                    if (string.Equals(name, tool, StringComparison.OrdinalIgnoreCase) && !hits.Contains(tool))
                        hits.Add(tool);
                }
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        return (string[])hits.ToArray(typeof(string));
    }

    // Проверяет фактические внешние изменения частот и лимитов ЦП/ГП в ОС (по образцу v0.1.9.2).
    public static string[] DetectExternalPowerModifications(VoltraSettings settings, bool isEn = false)
    {
        List<string> findings = [];
        try
        {
            using Process? nv = Process.Start(new ProcessStartInfo
            {
                FileName = "nvidia-smi.exe",
                Arguments = "--query-gpu=power.limit,enforced.power.limit,power.default_limit --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            if (nv is not null)
            {
                string raw = nv.StandardOutput.ReadToEnd();
                nv.WaitForExit(2000);
                string first = raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                string[] cols = first.Split(',');
                if (cols.Length >= 3)
                {
                    bool okLim = double.TryParse(cols[0].Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double limW);
                    bool okEnf = double.TryParse(cols[1].Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double enfW);
                    bool okDef = double.TryParse(cols[2].Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double defW);
                    double nowW = okLim ? limW : (okEnf ? enfW : -1);
                    double expectedW = okDef ? defW * (SnapGpuPercent(settings.GpuPowerLimitPercent) / 100.0) : -1;
                    bool matchesOwn = settings.GpuPowerLimitPercent < 100 && nowW > 0 && expectedW > 0 && Math.Abs(nowW - expectedW) <= 2.5;
                    if (!matchesOwn && nowW > 0 && okDef && defW > 0 && Math.Abs(nowW - defW) > 1.5)
                    {
                        int pct = (int)Math.Round((nowW / defW) * 100.0);
                        findings.Add(isEn
                            ? $"GPU power limit changed externally: {nowW:0} W ({pct}%) vs stock {defW:0} W (NVIDIA App / tuning tool)"
                            : $"Лимит мощности ГП изменён вне программы: {nowW:0} Вт ({pct}%) вместо штатных {defW:0} Вт (NVIDIA App / утилита разгона)");
                    }
                }
            }
        }
        catch { }

                try
        {
            using Process? p = Process.Start(new ProcessStartInfo
            {
                FileName = "nvidia-smi.exe",
                Arguments = "--query-gpu=power.limit,power.default_limit --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            if (p is not null)
            {
                string line = p.StandardOutput.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                p.WaitForExit(2000);
                string[] parts = line.Split(',');
                if (parts.Length >= 2 &&
                    double.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double nowW) &&
                    double.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double defW) &&
                    defW > 0 && Math.Abs(nowW - defW) > 1.5)
                {
                    findings.Add(isEn
                        ? $"GPU power limit differs from factory default via nvidia-smi ({nowW:0} W vs {defW:0} W)"
                        : $"Лимит мощности ГП отличается от заводского в nvidia-smi ({nowW:0} Вт вместо {defW:0} Вт)");
                }
            }
        }
        catch { }
        try
        {
            using Process? pc = Process.Start(new ProcessStartInfo
            {
                FileName = PowerCfgPath,
                Arguments = "/query SCHEME_CURRENT SUB_PROCESSOR",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            if (pc is not null)
            {
                string dump = pc.StandardOutput.ReadToEnd();
                pc.WaitForExit(2500);
                int capMhz = ReadAcHexIndex(dump, "PROCFREQMAX");
                int capPct = ReadAcHexIndex(dump, "PROCTHROTTLEMAX");
                if (capMhz > 0)
                    findings.Add(isEn ? $"Windows CPU frequency cap is active ({capMhz} MHz)" : $"В Windows программно ограничена частота ЦП ({capMhz} МГц)");
                if (capPct > 0 && capPct < 100 && capPct != settings.CpuMaxStatePercent)
                    findings.Add(isEn ? $"Windows CPU max state is capped externally ({capPct}%)" : $"В Windows программно урезан лимит ЦП ({capPct}%)");
            }
        }
        catch { }

        return [.. findings];
    }

    private static int ReadAcHexIndex(string dump, string alias)
    {
        var m = System.Text.RegularExpressions.Regex.Match(
            dump,
            alias + @"[\s\S]*?(?:Текущий индекс настройки питания от сети|Current AC Power Setting Index):\s*0x([0-9a-fA-F]+)");
        return m.Success ? Convert.ToInt32(m.Groups[1].Value, 16) : -1;
    }

    public static double SnapGpuPercent(double rawPercent)
    {
        double snapped = Math.Round(rawPercent / GpuStepPercent) * GpuStepPercent;
        return Math.Clamp(snapped, 50.0, 100.0);
    }

    public static string GetIdleHint(bool isEn)
    {
        if (isEn)
            return "Voltage curve is not modified directly without kernel drivers.\nOnly official driver power limit and Windows CPU ceiling are used.";

        return "Кривая напряжения напрямую не меняется без драйверов ядра.\nИспользуются только штатный лимит мощности ГП и потолок ЦП Windows.";
    }

    public static string GetGpuHint(double percent, bool isEn)
    {
        double p = SnapGpuPercent(percent);
        if (Math.Max(p, 92.5) == p)
        {
            return isEn
                ? "92.5-100%: minimal heat drop while keeping near-stock boost clocks.\nSafe starting point for long sessions."
                : "92.5–100%: мягкое снижение нагрева почти без потери частот.\nПодходит как спокойный режим для долгих сессий.";
        }

        if (Math.Max(p, 85.0) == p)
        {
            return isEn
                ? "85-90%: noticeable power and fan noise reduction on most GPUs.\nCheck frame pacing during the 15-second test."
                : "85–90%: заметно тише вентиляторы и ниже нагрев под нагрузкой.\nПроверьте ровность кадра на 15-секундном тесте.";
        }

        return isEn
            ? "Below 85%: strong power cap that can lower peak boost clocks.\nVerify stability and revert to factory limits on any stutter."
            : "Ниже 85%: жёсткое ограничение мощности со снижением пиковых частот.\nПри просадках верните заводские лимиты.";
    }

    public static PowerApplyOutcome Apply(GpuIdentity? gpu, double gpuPercent, int cpuPercent)
    {
        double snappedGpu = SnapGpuPercent(gpuPercent);
        int clampedCpu = Math.Clamp(cpuPercent, CpuMinPercent, CpuMaxPercent);

        string? gpuErr = null;
        if (gpu is not null)
        {
            IGpuProvider? provider = GpuDetector.SelectProvider(gpu);
            if (provider is not null)
                gpuErr = provider.TryApplyPowerLimitPercent(gpu, snappedGpu);
        }

        bool cpuOk = SetCpuMaxState(clampedCpu);
        if (gpuErr is null && cpuOk)
            return new PowerApplyOutcome(true, $"gpu={snappedGpu:0.#}%;cpu={clampedCpu}%");

        return new PowerApplyOutcome(false, $"gpu={gpuErr ?? "ok"};cpu={(cpuOk ? "ok" : "powercfg_failed")}");
    }

    public static void ResetToFactory(GpuIdentity? gpu)
    {
        if (gpu is not null)
        {
            IGpuProvider? provider = GpuDetector.SelectProvider(gpu);
            provider?.TryResetLimits(gpu);
        }

        SetCpuMaxState(CpuMaxPercent);
    }

    private static bool SetCpuMaxState(int percent)
    {
        if (!File.Exists(PowerCfgPath))
            return false;

        int clamped = Math.Clamp(percent, CpuMinPercent, CpuMaxPercent);
        int codeAc = RunPowerCfg($"/SETACVALUEINDEX SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX {clamped}");
        int codeDc = RunPowerCfg($"/SETDCVALUEINDEX SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX {clamped}");
        int codeApply = RunPowerCfg("/SETACTIVE SCHEME_CURRENT");
        return codeAc == 0 && codeDc == 0 && codeApply == 0;
    }

    private static int RunPowerCfg(string arguments)
    {
        try
        {
            using Process? proc = Process.Start(new ProcessStartInfo
            {
                FileName = PowerCfgPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });

            if (proc is null)
                return -1;

            proc.WaitForExit(3000);
            return proc.ExitCode;
        }
        catch
        {
            return -1;
        }
    }
}