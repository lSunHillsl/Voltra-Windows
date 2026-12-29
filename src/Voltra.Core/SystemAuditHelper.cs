using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Voltra.Core;

public sealed record SystemAuditReport(string[] Overlays, double FreeRamGb, bool LowRamWatchdog, bool LowSpecProfile);

public static class SystemAuditHelper
{
    public static readonly string[] OptionalServices =
    [
        "WSearch", "DiagTrack", "SysMain", "wuauserv", "LightingService", "ArmouryCrateService"
    ];

    private static readonly string[] ProtectedFps =
    [
        "CapFrameX", "PresentMon", "MSIAfterburner", "RTSS", "fraps"
    ];

    private static readonly string[] KnownOverlays =
    [
        "Discord", "GameBar", "GameBarPresenceWriter", "Overwolf", "SteamWebHelper"
    ];

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemStatus
    {
        public uint Length;
        public uint Load;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPage;
        public ulong AvailPage;
        public ulong TotalVirt;
        public ulong AvailVirt;
        public ulong AvailExt;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemStatus buf);

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    // Проверяет оверлеи и свободную память, не трогая утилиты замера FPS и VPN.
    public static SystemAuditReport RunAudit()
    {
        var hits = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                string n = p.ProcessName;
                if (Array.Exists(ProtectedFps, x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (ProtectedApps.ActiveTunnelProcesses.Contains(n))
                    continue;
                if (Array.Exists(KnownOverlays, x => x.Equals(n, StringComparison.OrdinalIgnoreCase)) && seen.Add(n))
                    hits.Add(n);
            }
            catch { }
            finally { p.Dispose(); }
        }

        double freeGb = 0.0;
        double totalGb = 0.0;
        try
        {
            MemStatus st = new() { Length = (uint)Marshal.SizeOf<MemStatus>() };
            if (GlobalMemoryStatusEx(ref st))
            {
                freeGb = Math.Round(st.AvailPhys / 1073741824.0, 2);
                totalGb = Math.Round(st.TotalPhys / 1073741824.0, 1);
            }
        }
        catch { }

        bool lowSpec = Environment.ProcessorCount <= 4 || (totalGb > 0 && totalGb <= 8.5);
        return new SystemAuditReport(hits.ToArray(), freeGb, freeGb > 0 && freeGb < 2.5, lowSpec);
    }

    // Аккуратно сжимает рабочий набор памяти у обычных фоновых программ, не задевая защиту и VPN.
    public static int TrimBackgroundWorkingSets()
    {
        int trimmed = 0;
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                string n = p.ProcessName;
                if (ProtectedApps.IsProtectedProcessName(n))
                    continue;
                if (Array.Exists(ProtectedFps, x => x.Equals(n, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (EmptyWorkingSet(p.Handle))
                    trimmed++;
            }
            catch { }
            finally { p.Dispose(); }
        }
        return trimmed;
    }
}
