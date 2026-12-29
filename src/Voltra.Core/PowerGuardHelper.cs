using System;
using System.Diagnostics;
namespace Voltra.Core;
public sealed record PowerBarrierState(bool NeedsDisclaimer, string[] ActiveExternalTools, bool TdrResetTriggered, bool GpuPowerLocked = false, string LockReason = "", string[]? ExternalModifications = null);
public static class PowerGuardHelper
{
    // Проверяет условия входа в раздел питания, внешние утилиты, TDR 4101 и мобильный или перепаянный ГП.
    public static PowerBarrierState Inspect(VoltraSettings settings, GpuIdentity? primaryGpu)
    {
        bool tdrHit = HasRecentTdrEvent(90000);
        if (tdrHit)
        {
            PowerLimitsController.ResetToFactory(primaryGpu);
            settings.GpuPowerLimitPercent = 100;
            settings.CpuMaxStatePercent = 100;
        }
        string gpuName = primaryGpu?.Name ?? PcSpecsReader.Read().GpuName;
        string lockReason = DetectGpuPowerLockReason(gpuName);
        bool gpuLocked = lockReason.Length != 0;
        if (gpuLocked)
            settings.GpuPowerLimitPercent = 100;
        string[] tools = PowerLimitsController.DetectExternalTuningTools();
        string[] extMods = PowerLimitsController.DetectExternalPowerModifications(settings);
        return new PowerBarrierState(!settings.PowerDisclaimerAccepted, tools, tdrHit, gpuLocked, lockReason, extMods);
    }
    // Определяет ноутбучный или перепаянный мобильный чип по имени адаптера и ответу nvidia-smi.
    public static string DetectGpuPowerLockReason(string gpuName)
    {
        string n = (gpuName ?? string.Empty).Trim();
        if (n.Contains("Laptop", StringComparison.OrdinalIgnoreCase) || n.Contains("Mobile", StringComparison.OrdinalIgnoreCase) || n.Contains("Max-Q", StringComparison.OrdinalIgnoreCase))
            return "Мобильный ГП: лимит мощности заблокирован";
        if (n.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || n.Contains("GeForce", StringComparison.OrdinalIgnoreCase) || n.Contains("RTX", StringComparison.OrdinalIgnoreCase) || n.Contains("GTX", StringComparison.OrdinalIgnoreCase))
        {
            string probe = QueryNvidiaPowerRange();
            if (probe.Contains("N/A", StringComparison.OrdinalIgnoreCase) || probe.Contains("Not Supported", StringComparison.OrdinalIgnoreCase) || probe.Contains("Insufficient", StringComparison.OrdinalIgnoreCase))
                return "Перепаянный или урезанный VBIOS: лимит мощности ГП недоступен";
        }
        return string.Empty;
    }
    // Запрашивает штатный диапазон мощности у nvidia-smi без изменения настроек карты.
    /* Кэшируем ответ nvidia-smi на время работы приложения. */ private static string? _cachedPowerRange; private static string QueryNvidiaPowerRange()
    {
        if (_cachedPowerRange is not null) return _cachedPowerRange;
        try
        {
            var psi = new ProcessStartInfo { FileName = "nvidia-smi.exe", Arguments = "--query-gpu=power.min_limit,power.max_limit --format=csv,noheader", UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using Process? p = Process.Start(psi);
            if (p is null) return string.Empty;
            string txt = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            if (!string.IsNullOrWhiteSpace(txt)) _cachedPowerRange = txt;
            return txt;
        }
        catch { return string.Empty; }
    }

    // Проверяет событие сброса видеодрайвера TDR (Event ID 4101) за заданное окно.
    public static bool HasRecentTdrEvent(long windowMs)
    {
        string q = "*[System[EventID=4101 and TimeCreated[timediff(@SystemTime) <= " + windowMs + "]]]";
        string args = "qe System /q:\"" + q + "\" /c:1 /rd:true /f:xml";
        try
        {
            var psi = new ProcessStartInfo { FileName = "wevtutil.exe", Arguments = args, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using Process? p = Process.Start(psi);
            if (p is null) return false;
            string xml = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            return xml.Contains("4101", StringComparison.Ordinal);
        }
        catch { return false; }
    }
}