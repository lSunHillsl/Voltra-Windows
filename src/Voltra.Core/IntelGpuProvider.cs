namespace Voltra.Core;

public sealed class IntelGpuProvider : IGpuProvider
{
    public GpuVendor Vendor => GpuVendor.Intel;

    public bool CanHandle(GpuIdentity identity) =>
        identity.Vendor == GpuVendor.Intel ||
        identity.PnpDeviceId.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase);

    public GpuPowerRange? TryReadPowerRange(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return null;

        return null;
    }

    public GpuTelemetrySample TryReadTelemetry(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return new GpuTelemetrySample(null, null, null, null, "intel_not_matched");

        return new GpuTelemetrySample(null, null, null, null, "intel_no_ring0_sensors");
    }

    public string? TryApplyPowerLimitPercent(GpuIdentity identity, double percentOfDefault)
    {
        if (!CanHandle(identity))
            return "intel_not_matched";

        return "intel_driver_power_limit_unsupported";
    }

    public void TryResetLimits(GpuIdentity identity)
    {
    }
}