using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Voltra.Core;

namespace Voltra.UI;

public enum SessionUiPhase
{
    Idle,
    WaitingForProcess,
    Active,
    RollingBack
}

public static class SessionLaunchFlow
{
    private static CancellationTokenSource? _watchCts;
    private static string _suppressedProcessKey = string.Empty;
    private static string _lastExePath = string.Empty;
    public static bool IsAutoAttachSuppressed(string exePath) => _suppressedProcessKey.Length != 0 && string.Equals(_suppressedProcessKey, NormalizeProcessKey(exePath), StringComparison.OrdinalIgnoreCase);
    public static void ClearSuppressedIfExited(System.Collections.Generic.ISet<string> runningNames) { if (_suppressedProcessKey.Length != 0 && !runningNames.Contains(_suppressedProcessKey)) _suppressedProcessKey = string.Empty; }

    public static SessionUiPhase CurrentPhase { get; private set; } = SessionUiPhase.Idle;
    public static string CurrentGameName { get; private set; } = string.Empty;
    public static int? CurrentPid { get; private set; }

    public static void LaunchAndWatch(App app, InstalledGameEntry game, string target, bool hasFrameGen, bool usedAltExe = false)
    {
        _CancelWatch();
        var cts = new CancellationTokenSource();
        _watchCts = cts;

        DateTime startLocal = DateTime.Now;
        bool en = string.Equals(app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase);

        string procKey = NormalizeProcessKey(game.ExePath);
        _suppressedProcessKey = string.Empty;
        _lastExePath = game.ExePath;
        var existingProcs = procKey.Length != 0 ? Process.GetProcessesByName(procKey) : [];
        bool alreadyAlive = existingProcs.Length != 0;
        foreach (var ep in existingProcs) ep.Dispose();

        CurrentGameName = game.Name;
        CurrentPid = null;
        CurrentPhase = alreadyAlive ? SessionUiPhase.Active : SessionUiPhase.WaitingForProcess;
        if (app.MainWindow is MainWindow mwStart)
            mwStart.NotifySessionStateChanged();

        if (!alreadyAlive && !string.IsNullOrWhiteSpace(target))
            SessionTransaction.StartWithUserToken(target, Path.GetDirectoryName(game.ExePath) ?? string.Empty);

        _ = Task.Run(async () =>
        {
            using Process? proc = SessionRunner.WaitForGameProcess(game.ExePath, cts.Token, 300);
            if (proc is null || cts.IsCancellationRequested)
            {
                if (!cts.IsCancellationRequested)
                    ResetToIdle(app);
                return;
            }

            SessionRunner.BeginSession(game, hasFrameGen, usedAltExe);
            CurrentGameName = game.Name;
            CurrentPid = proc.Id;
            CurrentPhase = SessionUiPhase.Active;

            app.Dispatcher.Invoke(() =>
            {
                if (app.MainWindow is MainWindow activeMw)
                {
                    activeMw.SetSessionActiveUi(true);
                    activeMw.NotifySessionStateChanged();
                }
            });

            try
            {
                await proc.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            }
            catch
            {
                return;
            }

            CurrentPhase = SessionUiPhase.RollingBack;
            CurrentPid = null;
            app.Dispatcher.Invoke(() =>
            {
                if (app.MainWindow is MainWindow rbMw)
                    rbMw.NotifySessionStateChanged();
            });

            TimeSpan dur = DateTime.Now - startLocal;
            CrashGuardReport crash = SessionTransaction.InspectEarlyExit(dur);
            string spanNote = dur.TotalMinutes >= 1 ? ((int)dur.TotalMinutes) + "м" : ((int)Math.Max(1, dur.TotalSeconds)) + "с";
            string outcome = crash.IsEarlyExit ? "откат" : "чисто";
            app.Settings.LastSessionNotes[game.ExePath] = spanNote + " · " + outcome;
            ClearStagedArchive(app);
            SessionRunner.EndSession(crash.IsEarlyExit ? "early_exit" : "game_exited");

            ResetToIdle(app);
        }, cts.Token);
    }

    public static void CancelAndRestore(App app, string reason = "manual_cancel")
    {
        if (reason.StartsWith("manual", StringComparison.OrdinalIgnoreCase) || reason.StartsWith("tray", StringComparison.OrdinalIgnoreCase)) _suppressedProcessKey = NormalizeProcessKey(_lastExePath);
        _CancelWatch();
        ClearStagedArchive(app);
        SessionRunner.EndSession(reason);
        ResetToIdle(app);
    }

    public static void _CancelWatch()
    {
        try { _watchCts?.Cancel(); _watchCts?.Dispose(); } catch { }
        _watchCts = null;
    }

    private static void ResetToIdle(App app)
    {
        CurrentPhase = SessionUiPhase.Idle;
        CurrentGameName = string.Empty;
        CurrentPid = null;
        app.Dispatcher.Invoke(() =>
        {
            if (app.MainWindow is MainWindow w)
            {
                w.SetSessionActiveUi(false);
                w.NotifySessionStateChanged();
            }
        });
    }

    internal static string NormalizeProcessKey(string exePath)
    {
        string key = Path.GetFileNameWithoutExtension(exePath);
        if (key.StartsWith("vconsole", StringComparison.OrdinalIgnoreCase))
            return "deadlock";
        return key;
    }

    internal static void ClearStagedArchive(App app)
    {
        if (app.Settings.StagedFrameGenArchivePath.Length == 0) return;
        app.Settings.StagedFrameGenArchivePath = "";
        JsonStore.WriteAtomic(StoragePaths.ConfigFile, app.Settings);
    }
}
