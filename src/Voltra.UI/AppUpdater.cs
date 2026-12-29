using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

namespace Voltra.UI;

public sealed record AppUpdateInfo(string Tag, Version Version, string DownloadUrl, string Notes, string? ExpectedSha256 = null);

public static class AppUpdater
{
    public const string RepoSlug = "lSunHillsl/Voltra-Windows";
    public static string ReleasesUrl => string.Concat("https://", "github.com/", RepoSlug, "/releases");
    public static string TelegramUrl => string.Concat("https://", "t.me/", "voltra_sunhills");

    private static string StagedExePath => Path.Combine(Path.GetTempPath(), "Voltra_update.exe");
    private static string StagedTagPath => Path.Combine(Path.GetTempPath(), "Voltra_update.tag");

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 2, 0);

    public static async Task<AppUpdateInfo?> CheckLatestAsync()
    {
        try
        {
            string url = string.Concat("https://", "api.github.com/repos/", RepoSlug, "/releases/latest");
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.UserAgent.ParseAdd("Voltra-Updater/0.2");
            req.Headers.Accept.ParseAdd("application/vnd.github+json");

            using var resp = await Http.SendAsync(req).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
                return null;

            await using var stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream).ConfigureAwait(false);
            var root = doc.RootElement;

            string tag = root.TryGetProperty("tag_name", out var tagEl) ? (tagEl.GetString() ?? "") : "";
            string cleanVer = tag.Trim().TrimStart('v', 'V');
            if (!Version.TryParse(cleanVer, out var remoteVer) || remoteVer <= CurrentVersion)
                return null;

            string exeUrl = string.Empty;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    string name = asset.TryGetProperty("name", out var nEl) ? (nEl.GetString() ?? "") : "";
                    if (name.Equals("Voltra.exe", StringComparison.OrdinalIgnoreCase) &&
                        asset.TryGetProperty("browser_download_url", out var uEl))
                    {
                        exeUrl = uEl.GetString() ?? "";
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(exeUrl))
                return null;

            string notes = root.TryGetProperty("body", out var bEl) ? (bEl.GetString() ?? "") : "";
            Match shaMatch = Regex.Match(notes, @"\b([0-9A-Fa-f]{64})\b");
            string? expectedSha = shaMatch.Success ? shaMatch.Groups[1].Value.ToUpperInvariant() : null;
            return new AppUpdateInfo(tag, remoteVer, exeUrl, notes, expectedSha);
        }
        catch
        {
            return null;
        }
    }

    public static async Task<bool> PreloadLatestAsync()
    {
        AppUpdateInfo? info = await CheckLatestAsync().ConfigureAwait(false);
        if (info is null)
            return false;
        try
        {
            await EnsureStagedAsync(info).ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static async Task PromptAndApplyAsync(Window owner, bool isEn, bool manual)
    {
        AppUpdateInfo? info = await CheckLatestAsync();
        if (info is null)
        {
            if (manual)
            {
                System.Windows.MessageBox.Show(
                    owner,
                    isEn
                        ? $"You are using the latest version ({CurrentVersion})."
                        : $"Установлена актуальная версия ({CurrentVersion}). Новых релизов на GitHub нет.",
                    "Voltra",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            return;
        }

        string msg = isEn
            ? $"New version {info.Tag} is available (current: {CurrentVersion}).\n\nClick Yes to close Voltra, install the update, and relaunch automatically, or No to update later."
            : $"Доступна новая версия {info.Tag} (текущая: {CurrentVersion}).\n\nНажмите «Да», чтобы закрыть Voltra, установить обновление и перезапустить программу, или «Нет», чтобы обновиться позже.";

        var answer = System.Windows.MessageBox.Show(owner, msg, "Voltra", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        await DownloadAndRestartAsync(owner, info, isEn);
    }

    private static async Task EnsureStagedAsync(AppUpdateInfo info)
    {
        if (File.Exists(StagedExePath) &&
            File.Exists(StagedTagPath) &&
            string.Equals((await File.ReadAllTextAsync(StagedTagPath).ConfigureAwait(false)).Trim(), info.Tag, StringComparison.OrdinalIgnoreCase) &&
            new FileInfo(StagedExePath).Length >= 256 * 1024 &&
            VerifySha256(StagedExePath, info.ExpectedSha256))
        {
            return;
        }

        using var req = new HttpRequestMessage(HttpMethod.Get, info.DownloadUrl);
        req.Headers.UserAgent.ParseAdd("Voltra-Updater/0.2");
        using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        await using (var fs = new FileStream(StagedExePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await resp.Content.CopyToAsync(fs).ConfigureAwait(false);
        }

        if (new FileInfo(StagedExePath).Length < 256 * 1024)
            throw new InvalidDataException("Downloaded binary is too small.");

        if (!VerifySha256(StagedExePath, info.ExpectedSha256))
            throw new InvalidDataException("SHA-256 checksum mismatch.");

        await File.WriteAllTextAsync(StagedTagPath, info.Tag, Encoding.UTF8).ConfigureAwait(false);
    }

    private static bool VerifySha256(string filePath, string? expectedHex)
    {
        if (string.IsNullOrWhiteSpace(expectedHex))
            return true;
        using var fs = File.OpenRead(filePath);
        string actual = Convert.ToHexString(SHA256.HashData(fs));
        return string.Equals(actual, expectedHex, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task DownloadAndRestartAsync(Window owner, AppUpdateInfo info, bool isEn)
    {
        string? targetExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(targetExe) || !File.Exists(targetExe))
            return;

        string scriptPath = Path.Combine(Path.GetTempPath(), "voltra_apply_update.cmd");

        try
        {
            await EnsureStagedAsync(info);

            int pid = Environment.ProcessId;
            string cmd = string.Join("\r\n",
            [
                "@echo off",
                "chcp 65001 >nul",
                ":waitloop",
                $"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul",
                "if not errorlevel 1 (",
                "  timeout /t 1 /nobreak >nul",
                "  goto waitloop",
                ")",
                $"move /Y \"{StagedExePath}\" \"{targetExe}\" >nul",
                $"del /Q \"{StagedTagPath}\" >nul 2>&1",
                $"start \"\" \"{targetExe}\"",
                "del \"%~f0\""
            ]);
            await File.WriteAllTextAsync(scriptPath, cmd, new UTF8Encoding(false));

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{scriptPath}\"",
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                UseShellExecute = false
            });

            TrayGuard.Release();
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            try { if (File.Exists(StagedExePath)) File.Delete(StagedExePath); } catch { }
            try { if (File.Exists(StagedTagPath)) File.Delete(StagedTagPath); } catch { }
            System.Windows.MessageBox.Show(
                owner,
                (isEn ? "Update failed: " : "Не удалось обновить Voltra: ") + ex.Message,
                "Voltra",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}