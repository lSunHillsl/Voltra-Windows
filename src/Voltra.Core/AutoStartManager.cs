using System.Diagnostics;

namespace Voltra.Core;

public static class AutoStartManager
{
    private const string TaskName = "Voltra_AutoStart";

    private static readonly string SchtasksPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.System),
        "schtasks.exe");

    public static bool IsTaskPresent()
    {
        if (!File.Exists(SchtasksPath))
            return false;

        int code = RunSchtasks($"/Query /TN \"{TaskName}\"");
        return code == 0;
    }

    public static void Sync(bool enabled, string? exePath = null)
    {
        if (!File.Exists(SchtasksPath))
            return;

        if (!enabled)
        {
            if (IsTaskPresent())
                RunSchtasks($"/Delete /TN \"{TaskName}\" /F");
            return;
        }

        string resolvedExe = string.IsNullOrWhiteSpace(exePath)
            ? (Environment.ProcessPath ?? string.Empty)
            : exePath.Trim();

        if (resolvedExe.Length == 0 || !File.Exists(resolvedExe))
            return;

        string taskRun = $"\\\"{resolvedExe}\\\" --minimized";
        RunSchtasks($"/Create /TN \"{TaskName}\" /TR \"{taskRun}\" /SC ONLOGON /RL HIGHEST /F");
    }

    public static void RefreshPathIfActive(bool settingEnabled, string? exePath = null)
    {
        if (!settingEnabled || !IsTaskPresent())
            return;

        Sync(true, exePath);
    }

    private static int RunSchtasks(string arguments)
    {
        try
        {
            using Process? proc = Process.Start(new ProcessStartInfo
            {
                FileName = SchtasksPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });

            if (proc is null)
                return -1;

            proc.WaitForExit(4000);
            return proc.ExitCode;
        }
        catch
        {
            return -1;
        }
    }
}