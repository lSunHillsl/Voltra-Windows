using System.Collections;
using System.Diagnostics;

namespace Voltra.Core;

// Короткая сводка того, что уже лежит в папке игры и чего не хватает выбранному моду.
public sealed record GameDependencyReport(
    string GameDir,
    bool HasDlssUpscaler,
    bool HasDlssFrameGen,
    bool HasStreamline2x,
    string StreamlineVersion,
    bool HasFidelityFxFg,
    bool HasXeSsFg,
    bool IsReEngine,
    bool HasReFramework,
    string SuggestedProxyDll,
    string[] MissingRuntimeIds);

// Просматривает папку игры и вложенные подпапки с библиотеками перед подключением генерации кадров.
public static class GameDependencyAudit
{
    private static readonly string[] ProxyCandidates =
    [
        "version.dll",
        "winmm.dll",
        "dxgi.dll",
        "dbghelp.dll"
    ];

    // Проверяет файлы рядом с .exe игры и собирает список библиотек, которых не хватает выбранному пакету.
    public static GameDependencyReport Inspect(string gameExePath, FrameGenPackageSpec package)
    {
        string gameDir = Path.GetDirectoryName(gameExePath) ?? string.Empty;
        if (gameDir.Length == 0 || !Directory.Exists(gameDir))
        {
            return new GameDependencyReport(
                gameDir, false, false, false, string.Empty,
                false, false, false, false, "version.dll", package.RequiredRuntimeIds);
        }

        ArrayList dllPaths = new();
        CollectDlls(gameDir, 0, 3, dllPaths);

        bool hasDlss = false;
        bool hasDlssG = false;
        bool hasSlInterposer = false;
        bool hasSlDlssG = false;
        bool hasSlPcl = false;
        bool hasFfx = false;
        bool hasXeSs = false;
        bool hasXeSsFg = false;
        bool hasDinput8 = File.Exists(Path.Combine(gameDir, "dinput8.dll"));
        string slVersion = string.Empty;

        foreach (object? item in dllPaths)
        {
            if (item is not string fullPath)
                continue;

            string name = Path.GetFileName(fullPath);
            if (name.StartsWith("nvngx_dlssg", StringComparison.OrdinalIgnoreCase))
            {
                hasDlssG = true;
            }
            else if (name.StartsWith("nvngx_dlss", StringComparison.OrdinalIgnoreCase) &&
                     !name.StartsWith("nvngx_dlssd", StringComparison.OrdinalIgnoreCase))
            {
                hasDlss = true;
            }
            else if (string.Equals(name, "sl.interposer.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasSlInterposer = true;
                slVersion = ReadFileVersionSafe(fullPath);
            }
            else if (string.Equals(name, "sl.dlss_g.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasSlDlssG = true;
            }
            else if (string.Equals(name, "sl.pcl.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasSlPcl = true;
            }
            else if (name.StartsWith("amd_fidelityfx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(name, "amdxcffx64.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasFfx = true;
            }
            else if (string.Equals(name, "libxess_fg.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasXeSsFg = true;
            }
            else if (string.Equals(name, "libxess.dll", StringComparison.OrdinalIgnoreCase))
            {
                hasXeSs = true;
            }
        }

        bool hasStreamline2x = hasSlInterposer && hasSlDlssG && hasSlPcl &&
            (slVersion.Length == 0 || slVersion.StartsWith("2.", StringComparison.Ordinal));

        bool isReEngine = File.Exists(Path.Combine(gameDir, "re_chunk_000.pak")) ||
            Directory.GetFiles(gameDir, "re_chunk_*.pak").Length != 0;

        string freeProxy = PickFreeProxyDll(gameDir);

        ArrayList missing = new();
        foreach (string req in package.RequiredRuntimeIds)
        {
            if (string.Equals(req, "streamline_2x", StringComparison.OrdinalIgnoreCase) && !hasStreamline2x)
                missing.Add(req);
            else if (string.Equals(req, "fidelityfx_fg", StringComparison.OrdinalIgnoreCase) && !hasFfx)
                missing.Add(req);
            else if (string.Equals(req, "xess_fg", StringComparison.OrdinalIgnoreCase) && !(hasXeSs && hasXeSsFg))
                missing.Add(req);
        }

        if (isReEngine && !hasDinput8)
            missing.Add("reframework");

        return new GameDependencyReport(
            gameDir,
            hasDlss,
            hasDlssG,
            hasStreamline2x,
            slVersion,
            hasFfx,
            hasXeSsFg,
            isReEngine,
            hasDinput8,
            freeProxy,
            (string[])missing.ToArray(typeof(string)));
    }

    // Обходит папку игры вглубь на заданное число уровней, не падая на закрытых каталогах.
    private static void CollectDlls(string dir, int depth, int maxDepth, ArrayList target)
    {
        try
        {
            foreach (string file in Directory.GetFiles(dir, "*.dll"))
                target.Add(file);

            if (depth == maxDepth)
                return;

            foreach (string sub in Directory.GetDirectories(dir))
                CollectDlls(sub, depth + 1, maxDepth, target);
        }
        catch
        {
        }
    }

    // Подбирает первое свободное имя загрузчика, чтобы не затереть уже стоящий мод или оверлей.
    private static string PickFreeProxyDll(string gameDir)
    {
        foreach (string candidate in ProxyCandidates)
        {
            if (!File.Exists(Path.Combine(gameDir, candidate)))
                return candidate;
        }

        return "version.dll";
    }

    // Читает номер версии DLL, а если файл без описания — спокойно возвращает пустую строку.
    private static string ReadFileVersionSafe(string path)
    {
        try
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
            return (info.FileVersion ?? string.Empty).Trim();
        }
        catch
        {
            return string.Empty;
        }
    }
}