namespace Voltra.Core;

public sealed class AmdGpuProvider : IGpuProvider
{
    public GpuVendor Vendor => GpuVendor.Amd;

    public bool CanHandle(GpuIdentity identity) =>
        identity.Vendor == GpuVendor.Amd ||
        identity.PnpDeviceId.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase);

    public GpuPowerRange? TryReadPowerRange(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return null;

        return null;
    }

    public GpuTelemetrySample TryReadTelemetry(GpuIdentity identity)
    {
        if (!CanHandle(identity))
            return new GpuTelemetrySample(null, null, null, null, "amd_not_matched");

        string note = identity.LooksLikeMobileOrFlashed
            ? "amd_mobile_or_flashed_safe_mode"
            : "amd_no_ring0_sensors";

        return new GpuTelemetrySample(null, null, null, null, note);
    }

    public string? TryApplyPowerLimitPercent(GpuIdentity identity, double percentOfDefault)
    {
        if (!CanHandle(identity))
            return "amd_not_matched";

        if (identity.LooksLikeMobileOrFlashed)
            return "amd_mobile_or_flashed_power_locked";

        return "amd_driver_power_limit_unsupported";
    }

    public void TryResetLimits(GpuIdentity identity)
    {
    }
}