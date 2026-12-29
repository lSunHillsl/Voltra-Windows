using Microsoft.Win32;
using System.Text;

namespace Voltra.Core;

public sealed record DisplaySyncStatus(
    int OsBuild,
    bool IsWindows11OrNewer,
    bool? WindowedOptimizationsEnabled,
    bool? VrrOptimizationEnabled,
    bool? NvidiaGSyncDatabasePresent,
    string SummaryRu,
    string SummaryEn);

public static class DisplaySyncReader
{
    private const string DirectXSettingsKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
    private const string NvidiaDrsDir = @"C:\ProgramData\NVIDIA Corporation\Drs";

    public static DisplaySyncStatus Read()
    {
        int build = Environment.OSVersion.Version.Build;
        bool isWin11 = Math.Max(build, 22000) == build;

        if (!isWin11)
        {
            return new DisplaySyncStatus(
                build,
                false,
                null,
                null,
                CheckNvidiaGSyncDb(),
                "Не поддерживается в Windows 10",
                "Not supported on Windows 10");
        }

        bool defaultOn = Math.Max(build, 22621) == build;
        bool windowedOpt = defaultOn;
        bool vrrOpt = defaultOn;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(DirectXSettingsKey);
            string raw = key?.GetValue("DirectXUserGlobalSettings") as string ?? string.Empty;
            if (raw.Length != 0)
            {
                windowedOpt = ParseFlag(raw, "SwapEffectUpgradeEnable", defaultOn);
                vrrOpt = ParseFlag(raw, "VRROptimizeEnable", defaultOn);
            }
        }
        catch
        {
        }

        bool? gsync = CheckNvidiaGSyncDb();
        string ru = $"Оконные игры: {(windowedOpt ? "вкл" : "выкл")}, VRR: {(vrrOpt ? "вкл" : "выкл")}";
        string en = $"Windowed opt: {(windowedOpt ? "on" : "off")}, VRR: {(vrrOpt ? "on" : "off")}";

        return new DisplaySyncStatus(build, true, windowedOpt, vrrOpt, gsync, ru, en);
    }

    private static bool ParseFlag(string settings, string keyName, bool fallback)
    {
        string[] items = settings.Split(';', StringSplitOptions.RemoveEmptyEntries);
        foreach (string item in items)
        {
            string[] pair = item.Split('=', 2);
            if (pair.Length == 2 &&
                string.Equals(pair[0].Trim(), keyName, StringComparison.OrdinalIgnoreCase))
            {
                string val = pair[1].Trim();
                if (val == "1")
                    return true;
                if (val == "0")
                    return false;
            }
        }

        return fallback;
    }

    private static bool? CheckNvidiaGSyncDb()
    {
        try
        {
            string[] files =
            [
                Path.Combine(NvidiaDrsDir, "nvdrsdb0.bin"),
                Path.Combine(NvidiaDrsDir, "nvdrsdb1.bin")
            ];

            bool anyExists = false;
            foreach (string file in files)
            {
                if (!File.Exists(file))
                    continue;

                anyExists = true;
                byte[] bytes = File.ReadAllBytes(file);
                string ascii = Encoding.ASCII.GetString(bytes);
                if (ascii.Contains("G-SYNC", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return anyExists ? false : null;
        }
        catch
        {
            return null;
        }
    }
}