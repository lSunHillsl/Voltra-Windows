using System.Diagnostics;

namespace Voltra.Core;

public static class ProtectedApps
{
    public static readonly HashSet<string> LockedSystemAndAntiCheat = new(StringComparer.OrdinalIgnoreCase)
    {
        "amd3dvcacheSvc", "nvdisplay.containerlocal", "NvContainerLocalSystem",
        "EasyAntiCheat", "EasyAntiCheat_EOS", "vgc", "vgk", "BEService", "mhyprot2", "HoYoKProtect",
        "GamingServices", "GamingServicesNet", "XblAuthManager", "XblGameSave", "XboxNetApiSvc",
        "Audiosrv", "AudioEndpointBuilder", "Dhcp", "Dnscache", "nsi", "Winmgmt", "RpcSs", "Power"
    };

    public static readonly HashSet<string> ActiveTunnelProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "winws", "winws2", "goodbyedpi", "zapret2",
        "v2rayn", "v2raytun", "amneziawg", "wireguard",
        "openvpn", "nekoray", "clash-verge", "hiddify"
    };

    public static readonly HashSet<string> DefaultSafeUserApps = new(StringComparer.OrdinalIgnoreCase)
    {
        "opera", "chrome", "msedge", "firefox", "browser", "brave", "vivaldi",
        "Telegram", "Discord", "DiscordPTB", "DiscordCanary", "WhatsApp",
        "AmneziaVPN", "Clash Verge"
    };

    public static bool HasActiveVpnOrDpiTunnel()
    {
        foreach (Process proc in Process.GetProcesses())
        {
            try
            {
                if (ActiveTunnelProcesses.Contains(proc.ProcessName))
                    return true;
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        return false;
    }

    public static bool IsProtectedProcessName(string processName)
    {
        return LockedSystemAndAntiCheat.Contains(processName)
            || ActiveTunnelProcesses.Contains(processName)
            || DefaultSafeUserApps.Contains(processName);
    }

    // Возвращает короткую роль защищённого процесса для списка в разделе системы.
    public static string DescribeRole(string processName, bool english)
    {
        string n = (processName ?? string.Empty).Trim();
        if (n.Length == 0) return string.Empty;
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        if (n.Equals("dwm", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("explorer", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("TextInputHost", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("ShellExperienceHost", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase))
            return english ? "shell" : "оболочка";
        if (n.Equals("xray", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("sing-box", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("nekobox", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("wireguard", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("openvpn", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("saiwin", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("winws", StringComparison.OrdinalIgnoreCase))
            return english ? "network" : "сеть";
        if (n.Equals("RTSS", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("MSIAfterburner", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("CapFrameX", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("PresentMon", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("fraps", StringComparison.OrdinalIgnoreCase))
            return english ? "FPS log" : "замер FPS";
        if (n.Contains("EasyAntiCheat", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("BEService", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("vgc", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("MRAC", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("ACE", StringComparison.OrdinalIgnoreCase))
            return english ? "anti-cheat" : "античит";
        return english ? "protected" : "защищён";
    }
}