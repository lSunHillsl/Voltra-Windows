using System.Collections;

namespace Voltra.Core;

public sealed record ShaderCacheReport(
    double TotalGigabytes,
    int ThresholdGigabytes,
    bool ExceedsThreshold,
    int RemovedFiles,
    double FreedGigabytes);

public static class ShaderCacheGuard
{
    public const string TitleRu = "Кэш шейдеров видеодрайвера";
    public const string NoteRu = "Старый кэш очищается при превышении порога";
    public const string TitleEn = "GPU driver shader cache";
    public const string NoteEn = "Older cache files are removed when the threshold is exceeded";

    public const int MinThresholdGb = 4;
    public const int MaxThresholdGb = 30;
    public const int StepThresholdGb = 2;
    public const int DefaultThresholdGb = 10;

    private const double BytesPerGigabyte = 1024.0 * 1024.0 * 1024.0;

    public static int SnapThresholdGb(int rawGb)
    {
        int snapped = (int)(Math.Round(rawGb / (double)StepThresholdGb) * StepThresholdGb);
        return Math.Clamp(snapped, MinThresholdGb, MaxThresholdGb);
    }

    public static string[] GetCandidateDirectories()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        string[] raw =
        [
            Path.Combine(localAppData, "NVIDIA", "DXCache"),
            Path.Combine(localAppData, "NVIDIA", "GLCache"),
            Path.Combine(appData, "NVIDIA", "ComputeCache"),
            Path.Combine(localAppData, "AMD", "DxCache"),
            Path.Combine(localAppData, "AMD", "DxcCache"),
            Path.Combine(localAppData, "Intel", "ShaderCache")
        ];

        ArrayList existing = new();
        foreach (string dir in raw)
        {
            if (Directory.Exists(dir))
                existing.Add(dir);
        }

        return (string[])existing.ToArray(typeof(string));
    }

    public static ShaderCacheReport InspectAndClean(int thresholdGb, bool cleanIfExceeded)
    {
        int snappedThreshold = SnapThresholdGb(thresholdGb);
        string[] dirs = GetCandidateDirectories();
        ArrayList allFiles = new();
        long totalBytes = 0;

        foreach (string dir in dirs)
            CollectFiles(dir, allFiles, ref totalBytes);

        double totalGb = Math.Round(totalBytes / BytesPerGigabyte, 2);
        bool exceeds = Math.Max(totalGb, snappedThreshold) == totalGb && totalGb != snappedThreshold;

        if (!cleanIfExceeded || !exceeds)
            return new ShaderCacheReport(totalGb, snappedThreshold, exceeds, 0, 0.0);

        DateTime cutoffUtc = DateTime.UtcNow.AddDays(-3);
        long targetBytes = (long)(snappedThreshold * 0.85 * BytesPerGigabyte);
        long remainingBytes = totalBytes;
        long freedBytes = 0;
        int removed = 0;

        foreach (object? item in allFiles)
        {
            if (Math.Min(remainingBytes, targetBytes) == remainingBytes)
                break;

            if (item is not FileInfo info)
                continue;

            try
            {
                if (info.LastWriteTimeUtc == cutoffUtc || Math.Min(info.LastWriteTimeUtc.Ticks, cutoffUtc.Ticks) == info.LastWriteTimeUtc.Ticks)
                {
                    long len = info.Length;
                    info.Delete();
                    freedBytes += len;
                    remainingBytes -= len;
                    removed++;
                }
            }
            catch
            {
            }
        }

        double freedGb = Math.Round(freedBytes / BytesPerGigabyte, 2);
        return new ShaderCacheReport(totalGb, snappedThreshold, true, removed, freedGb);
    }

    private static void CollectFiles(string rootDir, ArrayList target, ref long totalBytes)
    {
        try
        {
            DirectoryInfo dirInfo = new(rootDir);
            foreach (FileInfo file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                try
                {
                    totalBytes += file.Length;
                    target.Add(file);
                }
                catch
                {
                }
            }
        }
        catch
        {
        }
    }
}