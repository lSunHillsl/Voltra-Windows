namespace Voltra.Core;

public sealed class ProcessRule
{
    public string Name { get; set; } = string.Empty;
    public string Action { get; set; } = "Ignore";
}

public sealed class FavoriteGameEntry
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedExePath { get; set; } = string.Empty;
}

public sealed class VoltraSettings
{
    public int SchemaVersion { get; set; } = 2;
    public string Language { get; set; } = "ru";
    public string ThemeName { get; set; } = "Dark Cyan";
    public int WindowOpacityPercent { get; set; } = 94;

    public bool AutoStartWithWindows { get; set; } = false;
    public bool AutoAttachExternalGames { get; set; } = true;
    public bool TrayTelemetryTooltip { get; set; } = false;
    public bool AutopilotEnabled { get; set; } = false;

    public bool CheckUpdatesOnStartup { get; set; } = true;
    public bool DownloadUpdatesInBackground { get; set; } = false;
    public string SkippedUpdateVersion { get; set; } = string.Empty;

    public bool TelemetryAsked { get; set; } = false;
    public bool TelemetryEnabled { get; set; } = false;
    public string LogsDir { get; set; } = string.Empty;
    public string ModsDir { get; set; } = string.Empty;
    public string CustomDownloadsDir { get; set; } = string.Empty;
    public string CustomFpsLogsDir { get; set; } = string.Empty;

    public string ShaderCacheGuardMode { get; set; } = "Ask";
    public int ShaderCacheThresholdGb { get; set; } = 10;
    public string LastGpuDriverVer { get; set; } = string.Empty;

    public bool PowerDisclaimerAccepted { get; set; } = false;
    public int GpuPowerLimitPercent { get; set; } = 100;
    public int CpuMaxStatePercent { get; set; } = 100;
    public int PowerApplyDelaySeconds { get; set; } = 6;
    public bool LaptopCpuToGpuProfile { get; set; } = false;

    public List<string> Services { get; set; } = ["WSearch", "DiagTrack", "SysMain", "wuauserv"];
    public List<ProcessRule> ProcessRules { get; set; } = [];
    public List<FavoriteGameEntry> Favorites { get; set; } = [];
    public List<string> HiddenGames { get; set; } = [];
    public string LastGameExePath { get; set; } = string.Empty;
    public string LastSeenVersion { get; set; } = string.Empty;

    public static string NormalizeExePath(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return string.Empty;

        try
        {
            return Path.GetFullPath(rawPath.Trim()).TrimEnd('\\').ToLowerInvariant();
        }
        catch
        {
            return rawPath.Trim().TrimEnd('\\').ToLowerInvariant();
        }
    }

    public int CountExistingFavorites(IEnumerable<string> libraryExePaths)
    {
        HashSet<string> known = new(
            libraryExePaths.Select(NormalizeExePath).Where(static p => p.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        return Favorites.Count(f =>
            !string.IsNullOrEmpty(f.NormalizedExePath) &&
            known.Contains(NormalizeExePath(f.NormalizedExePath)));
    }
    public bool ShowSessionSummaryCard { get; set; } = true;
    public bool UiAnimationsEnabled { get; set; } = true;
    // Хранит короткую отметку длительности и исхода прошлой сессии по пути игры.
    public System.Collections.Generic.Dictionary<string, string> LastSessionNotes { get; set; } = new(System.StringComparer.OrdinalIgnoreCase);
    // Включает поиск свежих логов FPS после сессии (по умолчанию выключен).
    public bool CollectExternalFpsLogs { get; set; } = false;
    // Показывает, прошёл ли пользователь первичную настройку.
    public bool FirstRunCompleted { get; set; } = false;
    // Запоминает версию, для которой уже показывался патчноут после загрузки.
    public string LastSeenPatchNotesVersion { get; set; } = "";
    // Путь к архиву мода генерации кадров на следующую сессию.
    public string StagedFrameGenArchivePath { get; set; } = "";
}
