using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
namespace Voltra.Core;
public sealed record FpsLogSummary(double Average, double Min, double Max, double Low1, double Low01, string SourceName, string FileName);
public static class FpsLogReader {
    // Ищем папки замеров только для CapFrameX, PresentMon, Afterburner/RTSS и Fraps.
    public static IReadOnlyList<string> FindLogFolders(string? customFolder) {
        var list = new List<string>();
        if (!string.IsNullOrWhiteSpace(customFolder)) list.Add(customFolder.Trim());
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        list.Add(Path.Combine(docs, "CapFrameX", "Captures"));
        list.Add(Path.Combine(docs, "PresentMon"));
        foreach (string n in new[] { "MSIAfterburner", "RTSS", "CapFrameX", "PresentMon", "fraps" })
            foreach (var pr in Process.GetProcessesByName(n)) {
                try { var d = Path.GetDirectoryName(pr.MainModule?.FileName); if (!string.IsNullOrEmpty(d)) { list.Add(d); list.Add(Path.Combine(d, "Benchmarks")); list.Add(Path.Combine(d, "Captures")); } } catch { } finally { pr.Dispose(); }
            }
        foreach (var drv in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)) {
            string r = drv.RootDirectory.FullName;
            foreach (var rel in new[] { @"Fraps\Benchmarks", "MSI Afterburner", @"Program Files (x86)\MSI Afterburner", @"Program Files\MSI Afterburner", @"CapFrameX\Captures", "PresentMon" })
                list.Add(Path.Combine(r, rel));
        }
        return list.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    // Берём свежий CSV или HML после старта сессии (без FrameView).
    public static FpsLogSummary? ReadLatestSince(DateTime sinceLocal, string? customFolder = null) {
        var opt = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true, MaxRecursionDepth = 3 };
        var files = new List<FileInfo>();
        foreach (string dir in FindLogFolders(customFolder))
            try { files.AddRange(new DirectoryInfo(dir).EnumerateFiles("*", opt).Where(f => f.LastWriteTime >= sinceLocal && f.Length > 128 && (f.Extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".hml", StringComparison.OrdinalIgnoreCase)) && !f.FullName.Contains("FrameView", StringComparison.OrdinalIgnoreCase))); } catch { }
        foreach (var fi in files.OrderByDescending(f => f.LastWriteTime)) { var res = ParseFile(fi); if (res != null) return res; }
        return null;
    }
    private static FpsLogSummary? ParseFile(FileInfo fi) {
        var vals = new List<double>(); var inv = CultureInfo.InvariantCulture;
        bool fFps = fi.Name.EndsWith("fps.csv", StringComparison.OrdinalIgnoreCase), fFt = fi.Name.EndsWith("frametimes.csv", StringComparison.OrdinalIgnoreCase), hml = fi.Extension.Equals(".hml", StringComparison.OrdinalIgnoreCase);
        try {
            int col = -1, cnt = 0;
            foreach (string raw in File.ReadLines(fi.FullName)) {
                if (++cnt > 4000) break;
                string ln = raw.Trim(); if (ln.Length == 0) continue;
                if (fFps) { if (double.TryParse(ln, NumberStyles.Float, inv, out var v) && v >= 5 && v <= 1000) vals.Add(Math.Round(v, 1)); }
                else if (fFt) { int c = ln.LastIndexOf((char)44); if (c >= 0 && double.TryParse(ln[(c + 1)..].Trim(), NumberStyles.Float, inv, out var ms) && ms > 1 && ms < 250) vals.Add(Math.Round(1000.0 / ms, 1)); }
                else if (hml) { var ps = ln.Split((char)44); if (col < 0) { col = Array.FindIndex(ps, x => x.Trim().Equals("Framerate", StringComparison.OrdinalIgnoreCase) || x.Trim().Equals("Frametime", StringComparison.OrdinalIgnoreCase)); continue; } if (col >= 2 && ps.Length > col && double.TryParse(ps[col].Trim(), NumberStyles.Float, inv, out var hv) && hv > 1 && hv <= 1000) vals.Add(Math.Round(hv, 1)); }
                else { foreach (var tk in ln.Split((char)44)) { var t = tk.Trim(); if (t.Contains((char)46) && double.TryParse(t, NumberStyles.Float, inv, out var ms) && ms > 1 && ms < 250) { vals.Add(Math.Round(1000.0 / ms, 1)); break; } } }
            }
        } catch { return null; }
        if (vals.Count < 20) return null;
        vals.Sort(); int n = vals.Count;
        string src = hml ? "Afterburner / RTSS" : (fFps || fFt) ? "Fraps" : fi.FullName.Contains("CapFrameX", StringComparison.OrdinalIgnoreCase) ? "CapFrameX" : "Intel PresentMon";
        return new FpsLogSummary(Math.Round(vals.Average(), 1), vals[0], vals[n - 1], vals[(int)(n * 0.01)], vals[(int)(n * 0.001)], src, fi.Name);
    }
}