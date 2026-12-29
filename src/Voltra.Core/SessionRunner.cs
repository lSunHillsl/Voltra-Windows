using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Voltra.Core;

public static class SessionRunner
{
    [DllImport("ntdll.dll")]
    private static extern int NtSetTimerResolution(uint desired, bool setRes, out uint current);

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);

    // Проверяет игры HoYoverse и Unity, где лучше оставлять обычный таймер Windows.
    public static bool IsHoyoUnity(string gameName) =>
        gameName.Contains("Genshin", StringComparison.OrdinalIgnoreCase) ||
        gameName.Contains("Honkai", StringComparison.OrdinalIgnoreCase) ||
        gameName.Contains("Star Rail", StringComparison.OrdinalIgnoreCase) ||
        gameName.Contains("Zenless Zone Zero", StringComparison.OrdinalIgnoreCase);

    // Проверяет наличие установленных модов, анлокера 120 FPS или пользовательской папки модов в каталоге игры (из v0.1.9.2).
    public static bool HasActiveGameModsOrUnlocker(InstalledGameEntry game, bool usedAltExe)
    {
        if (usedAltExe)
            return true;

        string gameDir = Path.GetDirectoryName(game.ExePath) ?? string.Empty;
        if (gameDir.Length == 0 || !Directory.Exists(gameDir))
            return false;

        foreach (string sub in new[] { "mods", "res_mods", "plugins", "BepInEx" })
        {
            string p = Path.Combine(gameDir, sub);
            if (Directory.Exists(p) && Directory.EnumerateFileSystemEntries(p).Any())
                return true;
        }

        foreach (string dll in new[] { "dinput8.dll", "OptiScaler.dll", "dlssg_to_fsr3_amd_is_better.dll" })
        {
            if (File.Exists(Path.Combine(gameDir, dll)))
                return true;
        }

        return false;
    }

    // Проверяет, включён ли повышенный лимит 120 FPS для Honkai: Star Rail в реестре.
    public static bool HasHsr120FpsConfigured()
    {
        try
        {
            using RegistryKey? rk = Registry.CurrentUser.OpenSubKey(@"Software\Cognosphere\Star Rail");
            if (rk is null)
                return false;
            foreach (string name in rk.GetValueNames())
            {
                if (!name.Contains("GraphicsSettings_Model", StringComparison.OrdinalIgnoreCase))
                    continue;
                object? val = rk.GetValue(name);
                string text = val is byte[] bytes ? System.Text.Encoding.UTF8.GetString(bytes) : val?.ToString() ?? string.Empty;
                if (text.Contains("\"FPS\":120", StringComparison.OrdinalIgnoreCase) || text.Contains("\"FPS\": 120", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        catch { }
        return false;
    }

    // Подготавливает единый снимок сессии в ActiveSession.lock и учитывает моды, анлокеры и 120 FPS.
    public static void BeginSession(InstalledGameEntry game, bool hasFrameGen, bool usedAltExe = false)
    {
        string gameDir = Path.GetDirectoryName(game.ExePath) ?? string.Empty;
        bool hasMods = HasActiveGameModsOrUnlocker(game, usedAltExe);
        bool keepNativeTimer = IsHoyoUnity(game.Name) || hasFrameGen || hasMods || (game.Name.Contains("Star Rail", StringComparison.OrdinalIgnoreCase) && HasHsr120FpsConfigured());
        string iniPath = !hasMods && gameDir.Length != 0 ? Path.Combine(gameDir, "Engine.ini") : string.Empty;
        int vramGb = PcSpecsReader.Read().VramGb;
        string touchedIni = iniPath.Length != 0 ? SessionTransaction.ApplyUeTexturePoolLimit(iniPath, vramGb) : string.Empty;

        UnifiedSessionLock snap = new()
        {
            GameName = game.Name,
            GameDir = gameDir,
            PowerSchemeGuid = ReadActivePowerGuid(),
            BaselineRelativeFiles = hasFrameGen ? SessionTransaction.CaptureDirFiles(gameDir) : [],
            EngineIniPath = touchedIni,
            StartedUtc = DateTime.UtcNow
        };
        SessionTransaction.SaveLock(snap);

        SetThreadExecutionState(0x80000003u);
        if (!keepNativeTimer)
            NtSetTimerResolution(5000u, true, out _);

        BindDiscreteGpuIdLocal(game.ExePath);
    }

    // Возвращает схему питания, таймер, временные файлы и убирает ActiveSession.lock одной операцией.
    public static void EndSession(string reason)
    {
        NtSetTimerResolution(156250u, false, out _);
        SetThreadExecutionState(0x80000000u);

        UnifiedSessionLock? snap = File.Exists(StoragePaths.SessionLockFile)
            ? JsonStore.ReadOrDefault<UnifiedSessionLock?>(StoragePaths.SessionLockFile, static () => null)
            : null;

        if (snap is not null)
        {
            SessionTransaction.RollbackDirChanges(snap);
            if (snap.PowerSchemeGuid.Length != 0)
                RunPowerCfg("/setactive " + snap.PowerSchemeGuid);
        }

        SessionModComposer.RestorePendingOverlayIfAny(0);
        try { if (File.Exists(StoragePaths.SessionLockFile)) File.Delete(StoragePaths.SessionLockFile); } catch { }
        try { if (File.Exists(SessionTransaction.LegacySystemLockFile)) File.Delete(SessionTransaction.LegacySystemLockFile); } catch { }
    }

    // Ждём появления игры после двойного лаунчера до 300 сек с отменой.
    public static Process? WaitForGameProcess(string exeName, CancellationToken ct, int maxSeconds = 300)
    {
        string target = Path.GetFileNameWithoutExtension(exeName); if (target.StartsWith("vconsole", StringComparison.OrdinalIgnoreCase)) target = "deadlock";
        if (target.Length == 0) return null;
        DateTime deadline = DateTime.UtcNow.AddSeconds(maxSeconds);
        while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
        {
            Process[] found = Process.GetProcessesByName(target);
            if (found.Length != 0)
                return found[0];
            ct.WaitHandle.WaitOne(1000);
        }
        return null;
    }

    private static void BindDiscreteGpuIdLocal(string exePath)
    {
        if (exePath.Length == 0 || !File.Exists(exePath)) return;
        try
        {
            using RegistryKey? rk = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences");
            rk?.SetValue(exePath, "GpuPreference=2;", RegistryValueKind.String);
        }
        catch { }
    }

    private static string ReadActivePowerGuid()
    {
        try
        {
            using Process? p = Process.Start(new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = "/getactivescheme",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            if (p is null) return string.Empty;
            string outTxt = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            foreach (string tok in outTxt.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (tok.Length == 36 && tok.Contains('-')) return tok.Trim();
        }
        catch { }
        return string.Empty;
    }

    private static void RunPowerCfg(string args)
    {
        try
        {
            using Process? p = Process.Start(new ProcessStartInfo { FileName = "powercfg.exe", Arguments = args, UseShellExecute = false, CreateNoWindow = true });
            p?.WaitForExit(2500);
        }
        catch { }
    }
    // Ищет живой процесс игры по имени бинарника или по каталогу установки.
    public static Process? FindRunningGameProcess(string exePath)
    {
        string key = Path.GetFileNameWithoutExtension(exePath);
        if (key.StartsWith("vconsole", StringComparison.OrdinalIgnoreCase)) key = "deadlock";
        if (key.Length != 0)
        {
            var byName = Process.GetProcessesByName(key);
            if (byName.Length != 0) { for (int i = 1; i < byName.Length; i++) byName[i].Dispose(); return byName[0]; }
        }
        string dir = Path.GetDirectoryName(exePath) ?? string.Empty;
        if (dir.Length == 0) return null;
        string prefix = dir.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        foreach (var pr in Process.GetProcesses())
        {
            try { string? fn = pr.MainModule?.FileName; /* Пропускаем репортеры ошибок, консоли и установщики из папки игры. */ string bn = Path.GetFileNameWithoutExtension(fn ?? string.Empty); bool helperBin = bn.Contains("crash", StringComparison.OrdinalIgnoreCase) || bn.Contains("unins", StringComparison.OrdinalIgnoreCase) || bn.Contains("vconsole", StringComparison.OrdinalIgnoreCase) || bn.Contains("redist", StringComparison.OrdinalIgnoreCase) || bn.Contains("dxsetup", StringComparison.OrdinalIgnoreCase); if (fn is not null && !helperBin && pr.MainWindowHandle != IntPtr.Zero && fn.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return pr; } catch { }
            pr.Dispose();
        }
        return null;
    }
}
