namespace Voltra.Core;

// Все пути, с которыми работает программа.
public static class StoragePaths
{
    public static string AppDataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Voltra");

    public static string LegacyAppDataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GameBooster_SunHills");

    public static string DefaultUserRootDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Voltra");

    public static string DefaultLogsDir => Path.Combine(DefaultUserRootDir, "Logs");
    public static string DefaultModsDir => Path.Combine(DefaultUserRootDir, "Mods");

    public static string ConfigFile => Path.Combine(AppDataDir, "GameBooster_SmartProfile.json");
    public static string CustomGamesFile => Path.Combine(AppDataDir, "GameBooster_CustomGames.json");
    public static string OverridesFile => Path.Combine(AppDataDir, "GameBooster_Overrides.json");
    public static string GamesDbFile => Path.Combine(AppDataDir, "games_db.json");
    public static string ThemesFile => Path.Combine(AppDataDir, "themes.json");
    public static string SnapshotsDir => Path.Combine(AppDataDir, "Snapshots");
    public static string ModOverlayLockFile => Path.Combine(Path.GetDirectoryName(SessionLockFile) ?? string.Empty, "ModOverlay.lock");
    public static string SessionLockFile => Path.Combine(AppDataDir, "ActiveSession.lock");

    // Готовит служебную папку настроек и при первом запуске подтягивает старые файлы.
    public static void EnsureAppDataReady()
    {
        MigrateLegacyAppDataIfNeeded();
        Directory.CreateDirectory(AppDataDir);
    }

    // Ищет готовые папки Logs или Mods рядом с Voltra.exe, ничего не создавая на диске.
    public static string? FindPortableUserDataFolder(bool isMods)
    {
        string baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.IsNullOrWhiteSpace(baseDir))
            return null;

        string[] names = isMods ? ["Mods", "mods"] : ["Logs", "logs"];
        foreach (string name in names)
        {
            string candidate = Path.Combine(baseDir, name);
            if (Directory.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        return null;
    }

    // Создаёт или подключает папку логов или модов только после выбора пользователя.
    public static string ConnectUserDataFolder(string? chosenPath, bool isMods)
    {
        string target = string.IsNullOrWhiteSpace(chosenPath)
            ? (isMods ? DefaultModsDir : DefaultLogsDir)
            : chosenPath.Trim();

        Directory.CreateDirectory(target);
        return target;
    }

    // Если осталась прежняя папка настроек, переносит из неё то, чего ещё нет в новой.
    private static void MigrateLegacyAppDataIfNeeded()
    {
        if (!Directory.Exists(LegacyAppDataDir))
            return;

        if (!Directory.Exists(AppDataDir))
        {
            try
            {
                Directory.Move(LegacyAppDataDir, AppDataDir);
                return;
            }
            catch
            {
                Directory.CreateDirectory(AppDataDir);
            }
        }

        CopyMissingEntries(LegacyAppDataDir, AppDataDir);
    }

    // Копирует только недостающие файлы, чтобы не затереть свежие настройки.
    private static void CopyMissingEntries(string sourceDir, string targetDir)
    {
        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string destFile = Path.Combine(targetDir, Path.GetFileName(file));
            if (!File.Exists(destFile))
            {
                try
                {
                    File.Copy(file, destFile, overwrite: false);
                }
                catch
                {
                }
            }
        }

        foreach (string subDir in Directory.GetDirectories(sourceDir))
        {
            string destSub = Path.Combine(targetDir, Path.GetFileName(subDir));
            Directory.CreateDirectory(destSub);
            CopyMissingEntries(subDir, destSub);
        }
    }
}