using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace Voltra.Core;

public sealed class UnifiedSessionLock
{
    public string GameName { get; set; } = string.Empty;
    public string GameDir { get; set; } = string.Empty;
    public string PowerSchemeGuid { get; set; } = string.Empty;
    public string[] StoppedServices { get; set; } = [];
    public string[] BaselineRelativeFiles { get; set; } = [];
    public string EngineIniPath { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
}

public sealed record CrashGuardReport(bool IsEarlyExit, string Summary, string FaultModule);

public static class SessionTransaction
{
    public static string LegacySystemLockFile => Path.Combine(StoragePaths.AppDataDir, "ActiveSystem.lock");

    // Снимает список файлов в папке игры до старта сессии.
    public static string[] CaptureDirFiles(string gameDir)
    {
        if (string.IsNullOrWhiteSpace(gameDir) || !Directory.Exists(gameDir)) return [];
        var opts = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true, MaxRecursionDepth = 3 };
        try { return Directory.EnumerateFiles(gameDir, "*", opts).Select(f => Path.GetRelativePath(gameDir, f)).ToArray(); }
        catch { return []; }
    }

    // Пишет единый ActiveSession.lock и убирает старый ActiveSystem.lock.
    public static void SaveLock(UnifiedSessionLock snap)
    {
        JsonStore.WriteAtomic(StoragePaths.SessionLockFile, snap);
        try { if (File.Exists(LegacySystemLockFile)) File.Delete(LegacySystemLockFile); } catch { }
    }

    // Подставляет лимит пула текстур в Engine.ini для карт с памятью до 8 ГБ.
    public static string ApplyUeTexturePoolLimit(string iniPath, int vramGb)
    {
        if (vramGb <= 0 || vramGb > 8 || string.IsNullOrWhiteSpace(iniPath) || !File.Exists(iniPath)) return string.Empty;
        string backup = iniPath + ".gb_bak";
        try
        {
            if (!File.Exists(backup)) File.Copy(iniPath, backup, true);
            int poolMb = vramGb <= 4 ? 1600 : (vramGb <= 6 ? 2400 : 3200);
            File.AppendAllText(iniPath, Environment.NewLine + "[SystemSettings]" + Environment.NewLine + "r.Streaming.PoolSize=" + poolMb + Environment.NewLine);
            return iniPath;
        }
        catch { return string.Empty; }
    }

    // Убирает новые файлы сессии, возвращает *.gb_bak и удаляет пустые подпапки.
    public static int RollbackDirChanges(UnifiedSessionLock snap)
    {
        int changed = 0;
        if (!string.IsNullOrWhiteSpace(snap.EngineIniPath))
        {
            string iniBak = snap.EngineIniPath + ".gb_bak";
            if (File.Exists(iniBak)) { try { File.Move(iniBak, snap.EngineIniPath, true); changed++; } catch { } }
        }
        if (string.IsNullOrWhiteSpace(snap.GameDir) || !Directory.Exists(snap.GameDir)) return changed;
        var baseline = new HashSet<string>(snap.BaselineRelativeFiles, StringComparer.OrdinalIgnoreCase);
        var touchedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string rel in CaptureDirFiles(snap.GameDir))
        {
            string full = Path.Combine(snap.GameDir, rel);
            if (rel.EndsWith(".gb_bak", StringComparison.OrdinalIgnoreCase))
            {
                try { File.Move(full, full[..^7], true); changed++; } catch { }
                continue;
            }
            if (baseline.Count > 0 && !baseline.Contains(rel))
            {
                string? parent = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(parent)) touchedDirs.Add(parent);
                if (DeleteWithRetry(full)) changed++;
                string bak = full + ".gb_bak";
                if (File.Exists(bak)) { try { File.Move(bak, full, true); changed++; } catch { } }
            }
        }
        string rootNorm = Path.GetFullPath(snap.GameDir).TrimEnd((char)92);
        foreach (string d in touchedDirs.OrderByDescending(x => x.Length))
        {
            string cur = Path.GetFullPath(d).TrimEnd((char)92);
            while (cur.Length > rootNorm.Length && Directory.Exists(cur) && !Directory.EnumerateFileSystemEntries(cur).Any())
            {
                try { Directory.Delete(cur, false); } catch { break; }
                string? up = Path.GetDirectoryName(cur);
                if (string.IsNullOrEmpty(up)) break;
                cur = up.TrimEnd((char)92);
            }
        }
        return changed;
    }

    // Проверяет ранний выход (до 20 сек) и свежие сбои Windows за 90 секунд.
    public static CrashGuardReport InspectEarlyExit(TimeSpan duration)
    {
        if (duration.TotalSeconds >= 20.0) return new CrashGuardReport(false, string.Empty, string.Empty);
        string mod = ReadRecentEventFault(90000);
        string text = mod.Length > 0 ? "Conflict module: " + mod : "Early exit under 20s; mod files rolled back.";
        return new CrashGuardReport(true, text, mod);
    }

    // Запускает игру через оболочку Windows с обычными правами пользователя.
    public static void StartWithUserToken(string target, string workingDir)
    {
        if (string.IsNullOrWhiteSpace(target)) return;
        try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = (char)34 + target + (char)34, WorkingDirectory = workingDir, UseShellExecute = true }); } catch { }
    }

    private static string ReadRecentEventFault(long windowMs) { string q = "*[System[(EventID=1000 or EventID=141) and TimeCreated[timediff(@SystemTime) <= " + windowMs + "]]]"; foreach (string log in new[] { "Application", "System" }) { try { var psi = new ProcessStartInfo { FileName = "wevtutil.exe", Arguments = "qe " + log + " /q:\"" + q + "\" /c:1 /rd:true /f:xml", UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true }; using var p = Process.Start(psi); if (p == null) continue; string xml = p.StandardOutput.ReadToEnd(); p.WaitForExit(2000); if (xml.Contains("LiveKernelEvent", StringComparison.OrdinalIgnoreCase)) return "LiveKernelEvent 141"; foreach (string dll in new[] { "dxgi.dll", "dinput8.dll", "version.dll", "winmm.dll", "nvngx", "amdxc64.dll" }) { if (xml.Contains(dll, StringComparison.OrdinalIgnoreCase)) return dll; } } catch { } } return string.Empty; }

    private static bool DeleteWithRetry(string path)
    {
        if (!File.Exists(path)) return false;
        for (int i = 0; i < 3; i++) { try { File.Delete(path); return true; } catch { Thread.Sleep(900); } }
        return false;
    }
}