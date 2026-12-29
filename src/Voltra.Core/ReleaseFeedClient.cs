using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace Voltra.Core;
public sealed record ReleaseCheckResult(bool Success, bool HasUpdate, string LatestTag, string ReleaseUrl, string Message);
public static class ReleaseFeedClient {
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    static ReleaseFeedClient() { Http.DefaultRequestHeaders.UserAgent.ParseAdd("Voltra-SunHills/0.2.0"); }
    // Запрашиваем последний опубликованный тег на GitHub Releases.
    public static async Task<ReleaseCheckResult> CheckLatestAsync(string repo, string current, bool en, CancellationToken ct = default) {
        string page = string.Concat("https://", "github", ".com/", repo.TrimStart('/'), "/releases");
        try {
            using var resp = await Http.GetAsync(string.Concat("https://", "api.github", ".com/repos/", repo.TrimStart('/'), "/releases/latest"), ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return new(false, false, current, page, en ? "No published tag yet." : "Опубликованного тега пока нет.");
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            string tag = doc.RootElement.TryGetProperty("tag_name", out var tp) ? (tp.GetString() ?? "").Trim() : "";
            string url = doc.RootElement.TryGetProperty("html_url", out var up) ? (up.GetString() ?? page) : page;
            bool newer = Version.TryParse(tag.TrimStart((char)118, (char)86), out var vr) && Version.TryParse(current.TrimStart((char)118, (char)86), out var vl) && vr > vl;
            string msg = newer ? (en ? $"New version: {tag}" : $"Доступна версия: {tag}") : (en ? $"Up to date ({current})." : $"Актуальная версия ({current}).");
            return new(true, newer, tag.Length > 0 ? tag : current, url, msg);
        } catch { return new(false, false, current, page, en ? "GitHub is unreachable." : "Нет связи с GitHub."); }
    }
}