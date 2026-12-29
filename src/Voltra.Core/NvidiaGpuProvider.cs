using System.Diagnostics;
using System.Globalization;

namespace Voltra.Core;

public sealed class NvidiaGpuProvider : IGpuProvider
{
    private static readonly string SmiPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.System),
        "nvidia-smi.exe");

    public GpuVendor Vendor => GpuVendor.Nvidia;

    public bool CanHandle(GpuIdentity identity) =>
        identity.Vendor == GpuVendor.Nvidia && File.Exists(SmiPath);

    public GpuPowerRange? TryReadPowerRange(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return null;

        string? line = RunSmi("--query-gpu=power.min_limit,power.default_limit,power.max_limit --format=csv,noheader,nounits");
        if (string.IsNullOrWhiteSpace(line))
            return null;

        string[] parts = line.Split(',');
        if (Math.Min(parts.Length, 3) != 3)
            return null;

        if (!TryParseDouble(parts[0], out double minW) ||
            !TryParseDouble(parts[1], out double defW) ||
            Math.Max(defW, 0) == 0)
        {
            return null;
        }

        double maxW = TryParseDouble(parts[2], out double parsedMax) && Math.Max(parsedMax, defW) == parsedMax
            ? parsedMax
            : defW;

        return new GpuPowerRange(minW, defW, maxW);
    }

    public GpuTelemetrySample TryReadTelemetry(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return new GpuTelemetrySample(null, null, null, null, "nvidia_smi_missing");

        string? line = RunSmi("--query-gpu=temperature.gpu,clocks.current.graphics,power.draw,memory.used --format=csv,noheader,nounits");
        if (string.IsNullOrWhiteSpace(line))
            return new GpuTelemetrySample(null, null, null, null, "nvidia_smi_empty");

        string[] parts = line.Split(',');
        if (Math.Min(parts.Length, 4) != 4)
            return new GpuTelemetrySample(null, null, null, null, "nvidia_smi_bad_format");

        int? tempC = TryParseDouble(parts[0], out double t) ? (int)Math.Round(t) : null;
        int? clockMhz = TryParseDouble(parts[1], out double c) ? (int)Math.Round(c) : null;
        double? watts = TryParseDouble(parts[2], out double w) ? w : null;
        int? vramMb = TryParseDouble(parts[3], out double v) ? (int)Math.Round(v) : null;

        return new GpuTelemetrySample(tempC, clockMhz, watts, vramMb, "ok");
    }

    public string? TryApplyPowerLimitPercent(GpuIdentity identity, double percentOfDefault)
    {
        GpuPowerRange? range = TryReadPowerRange(identity);
        if (range is null)
            return "power_range_unavailable";

        double rawWatts = range.DefaultWatts * (percentOfDefault / 100.0);
        double clamped = Math.Clamp(rawWatts, range.MinWatts, range.DefaultWatts);
        int targetWatts = (int)Math.Round(clamped);

        string? result = RunSmi($"-pl {targetWatts}");
        return result is null ? "nvidia_smi_pl_failed" : null;
    }

    public void TryResetLimits(GpuIdentity identity)
    {
        GpuPowerRange? range = TryReadPowerRange(identity);
        if (range is not null && Math.Max(range.DefaultWatts, 0) != 0)
            RunSmi($"-pl {(int)Math.Round(range.DefaultWatts)}");
    }

    private static string? RunSmi(string arguments)
    {
        try
        {
            using Process? proc = Process.Start(new ProcessStartInfo
            {
                FileName = SmiPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });

            if (proc is null)
                return null;

            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(2500);
            string firstLine = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            return firstLine.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}