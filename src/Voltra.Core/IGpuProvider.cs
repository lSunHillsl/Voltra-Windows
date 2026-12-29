namespace Voltra.Core;

public enum GpuVendor
{
    Unknown,
    Nvidia,
    Amd,
    Intel
}

public sealed record GpuIdentity(
    string Name,
    string PnpDeviceId,
    GpuVendor Vendor,
    string DriverVersion,
    bool LooksLikeMobileOrFlashed);

public sealed record GpuPowerRange(
    double MinWatts,
    double DefaultWatts,
    double MaxWatts);

public sealed record GpuTelemetrySample(
    int? TemperatureC,
    int? CoreClockMhz,
    double? PowerWatts,
    int? UsedVramMb,
    string Note);

public interface IGpuProvider
{
    GpuVendor Vendor { get; }
    bool CanHandle(GpuIdentity identity);
    GpuPowerRange? TryReadPowerRange(GpuIdentity identity);
    GpuTelemetrySample TryReadTelemetry(GpuIdentity identity);
    string? TryApplyPowerLimitPercent(GpuIdentity identity, double percentOfDefault);
    void TryResetLimits(GpuIdentity identity);
}