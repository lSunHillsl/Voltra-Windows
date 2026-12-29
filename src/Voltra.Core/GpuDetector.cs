using Microsoft.Win32;

namespace Voltra.Core;

public static class GpuDetector
{
    private const string DisplayClassKeyPath =
        @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    private static readonly IGpuProvider[] Providers =
    [
        new NvidiaGpuProvider(),
        new AmdGpuProvider(),
        new IntelGpuProvider()
    ];

    public static GpuIdentity[] DetectAll()
    {
        System.Collections.ArrayList found = new();

        using RegistryKey? classKey = Registry.LocalMachine.OpenSubKey(DisplayClassKeyPath);
        if (classKey is null)
            return [];

        foreach (string subName in classKey.GetSubKeyNames())
        {
            if (subName.Length != 4 || !subName.All(char.IsDigit))
                continue;

            using RegistryKey? adapterKey = classKey.OpenSubKey(subName);
            if (adapterKey is null)
                continue;

            string name = (adapterKey.GetValue("DriverDesc") as string ?? string.Empty).Trim();
            string pnpId = (adapterKey.GetValue("MatchingDeviceId") as string ?? string.Empty).Trim();
            string driverVer = (adapterKey.GetValue("DriverVersion") as string ?? string.Empty).Trim();

            if (name.Length == 0 && pnpId.Length == 0)
                continue;

            GpuVendor vendor = ResolveVendor(name, pnpId);
            bool mobileOrFlashed = DetectMobileOrFlashed(name, pnpId, vendor);
            found.Add(new GpuIdentity(name, pnpId, vendor, driverVer, mobileOrFlashed));
        }

        return (GpuIdentity[])found.ToArray(typeof(GpuIdentity));
    }

    public static IGpuProvider? SelectProvider(GpuIdentity identity)
    {
        foreach (IGpuProvider provider in Providers)
        {
            if (provider.CanHandle(identity))
                return provider;
        }

        return null;
    }

    private static GpuVendor ResolveVendor(string name, string pnpId)
    {
        if (pnpId.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("GeForce", StringComparison.OrdinalIgnoreCase))
        {
            return GpuVendor.Nvidia;
        }

        if (pnpId.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
        {
            return GpuVendor.Amd;
        }

        if (pnpId.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Intel", StringComparison.OrdinalIgnoreCase))
        {
            return GpuVendor.Intel;
        }

        return GpuVendor.Unknown;
    }

    private static bool DetectMobileOrFlashed(string name, string pnpId, GpuVendor vendor)
    {
        if (name.Contains("Laptop", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Mobile", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("M", StringComparison.Ordinal))
        {
            return true;
        }

        if (vendor == GpuVendor.Amd &&
            (pnpId.Contains("DEV_73EF", StringComparison.OrdinalIgnoreCase) ||
             (pnpId.Contains("DEV_73FF", StringComparison.OrdinalIgnoreCase) &&
              !pnpId.Contains("REV_C7", StringComparison.OrdinalIgnoreCase))))
        {
            return true;
        }

        return false;
    }
}