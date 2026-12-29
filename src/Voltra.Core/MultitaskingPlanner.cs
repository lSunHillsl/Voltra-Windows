using System.Collections;
using System.Diagnostics;

namespace Voltra.Core;

// Готовые режимы для фоновых программ на время игры.
public enum MultitaskingPreset
{
    GameOnly,
    GameAndVoice,
    WorkAndStream
}

// Что делать с программой: не трогать вообще, оставить рядом с игрой или притормозить.
public enum BackgroundPolicy
{
    Locked,
    Allow,
    Limit
}

// Одна строка в списке фоновых программ для экрана многозадачности.
public sealed record BackgroundAppEntry(
    string ProcessName,
    string DisplayTitle,
    bool IsRunningNow,
    bool IsCustomRule,
    BackgroundPolicy Policy);

// Собирает живой список работающих программ и совмещает выбранный пресет с личными правилами.
public static class MultitaskingPlanner
{
    private static readonly string[] VoiceApps =
    [
        "Discord", "DiscordPTB", "DiscordCanary", "Telegram", "TeamSpeak", "ts3client_win64"
    ];

    private static readonly string[] WorkApps =
    [
        "obs64", "obs32", "opera", "chrome", "msedge", "firefox", "browser", "brave", "vivaldi", "Code"
    ];

    // Приводит путь к файлу или имя процесса к чистому названию без папки и расширения .exe.
    public static string NormalizeProcessName(string? nameOrExePath)
    {
        if (string.IsNullOrWhiteSpace(nameOrExePath))
            return string.Empty;

        string raw = nameOrExePath.Trim().Trim('"');
        try
        {
            if (raw.Contains('\\') || raw.Contains('/') || raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                raw = Path.GetFileNameWithoutExtension(raw);
        }
        catch
        {
        }

        return raw.Trim();
    }

    // Сохраняет личное правило для программы, но не даёт трогать системные службы и VPN-туннели.
    public static void AddOrUpdateCustomRule(VoltraSettings settings, string nameOrExePath, bool allowParallel)
    {
        string normalized = NormalizeProcessName(nameOrExePath);
        if (normalized.Length == 0 || ProtectedApps.LockedSystemAndAntiCheat.Contains(normalized) ||
            ProtectedApps.ActiveTunnelProcesses.Contains(normalized))
        {
            return;
        }

        string action = allowParallel ? "Allow" : "Limit";
        foreach (ProcessRule rule in settings.ProcessRules)
        {
            if (string.Equals(rule.Name, normalized, StringComparison.OrdinalIgnoreCase))
            {
                rule.Action = action;
                return;
            }
        }

        settings.ProcessRules.Add(new ProcessRule { Name = normalized, Action = action });
    }

    // Показывает программы с окнами, активные VPN/DPI-туннели и сохранённые правила пользователя.
    public static BackgroundAppEntry[] BuildLiveSnapshot(VoltraSettings settings, MultitaskingPreset preset)
    {
        Hashtable seen = new(StringComparer.OrdinalIgnoreCase);
        ArrayList items = new();
        string selfName = NormalizeProcessName(Environment.ProcessPath);

        foreach (Process proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                if (name.Length == 0 || string.Equals(name, selfName, StringComparison.OrdinalIgnoreCase))
                    continue;

                bool hasWindow = proc.MainWindowHandle != IntPtr.Zero;
                bool isTunnel = ProtectedApps.ActiveTunnelProcesses.Contains(name);
                bool isUserRule = FindCustomRule(settings, name) is not null;

                if (!hasWindow && !isTunnel && !isUserRule)
                    continue;

                if (seen.ContainsKey(name))
                    continue;

                seen[name] = true;
                string title = hasWindow && proc.MainWindowTitle.Length != 0 ? proc.MainWindowTitle : name;
                BackgroundPolicy policy = ResolvePolicy(settings, preset, name, out bool custom);
                items.Add(new BackgroundAppEntry(name, title, true, custom, policy));
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        foreach (ProcessRule rule in settings.ProcessRules)
        {
            string name = NormalizeProcessName(rule.Name);
            if (name.Length == 0 || seen.ContainsKey(name))
                continue;

            seen[name] = true;
            BackgroundPolicy policy = ResolvePolicy(settings, preset, name, out bool custom);
            items.Add(new BackgroundAppEntry(name, name, false, custom, policy));
        }

        return (BackgroundAppEntry[])items.ToArray(typeof(BackgroundAppEntry));
    }

    // Решает судьбу одного процесса: сначала защита, потом личное правило, затем выбранный пресет.
    private static BackgroundPolicy ResolvePolicy(
        VoltraSettings settings,
        MultitaskingPreset preset,
        string processName,
        out bool isCustomRule)
    {
        isCustomRule = false;
        if (ProtectedApps.LockedSystemAndAntiCheat.Contains(processName) ||
            ProtectedApps.ActiveTunnelProcesses.Contains(processName))
        {
            return BackgroundPolicy.Locked;
        }

        if (processName.Equals("explorer", StringComparison.OrdinalIgnoreCase) || processName.Equals("textinputhost", StringComparison.OrdinalIgnoreCase) || processName.Equals("shellexperiencehost", StringComparison.OrdinalIgnoreCase) || processName.Equals("startmenuexperiencehost", StringComparison.OrdinalIgnoreCase) || processName.Equals("searchhost", StringComparison.OrdinalIgnoreCase) || processName.Equals("dwm", StringComparison.OrdinalIgnoreCase) || processName.Equals("ctfmon", StringComparison.OrdinalIgnoreCase)) return BackgroundPolicy.Locked;
        ProcessRule? custom = FindCustomRule(settings, processName);
        if (custom is not null)
        {
            isCustomRule = true;
            return (string.Equals(custom.Action, "Allow", StringComparison.OrdinalIgnoreCase) || string.Equals(custom.Action, "Ignore", StringComparison.OrdinalIgnoreCase))
                ? BackgroundPolicy.Allow
                : BackgroundPolicy.Limit;
        }

        if (preset == MultitaskingPreset.GameAndVoice && ContainsIgnoreCase(VoiceApps, processName))
            return BackgroundPolicy.Allow;

        if (preset == MultitaskingPreset.WorkAndStream && (processName.Equals("opera", StringComparison.OrdinalIgnoreCase) || processName.Equals("msedge", StringComparison.OrdinalIgnoreCase) || processName.Equals("chrome", StringComparison.OrdinalIgnoreCase) || processName.Equals("firefox", StringComparison.OrdinalIgnoreCase) || processName.Equals("brave", StringComparison.OrdinalIgnoreCase) || processName.Equals("vivaldi", StringComparison.OrdinalIgnoreCase) || processName.Equals("yandex", StringComparison.OrdinalIgnoreCase) || processName.Equals("browser", StringComparison.OrdinalIgnoreCase))) return BackgroundPolicy.Allow;
        if (preset == MultitaskingPreset.WorkAndStream &&
            (ContainsIgnoreCase(VoiceApps, processName) || ContainsIgnoreCase(WorkApps, processName)))
        {
            return BackgroundPolicy.Allow;
        }

        return BackgroundPolicy.Limit;
    }

    // Ищет, добавлял ли пользователь для этой программы отдельное правило раньше.
    private static ProcessRule? FindCustomRule(VoltraSettings settings, string processName)
    {
        foreach (ProcessRule rule in settings.ProcessRules)
        {
            if (string.Equals(NormalizeProcessName(rule.Name), processName, StringComparison.OrdinalIgnoreCase))
                return rule;
        }

        return null;
    }

    // Сравнивает имя процесса со списком без учёта заглавных и строчных букв.
    private static bool ContainsIgnoreCase(string[] list, string target)
    {
        foreach (string item in list)
        {
            if (string.Equals(item, target, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}