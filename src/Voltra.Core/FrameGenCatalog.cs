namespace Voltra.Core;

public enum ModSourcePolicy
{
    DirectGitHub,
    NexusWatchOnly
}

public enum FrameGenBackendKind
{
    NativeDlssG,
    Fsr3FrameGen,
    XeSsFrameGen,
    OptiFgFallback
}

public sealed record RuntimePackSpec(
    string Id,
    string DisplayName,
    string FolderName,
    string[] MarkerDlls);

public sealed record FrameGenPackageSpec(
    string Id,
    string DisplayName,
    ModSourcePolicy SourcePolicy,
    FrameGenBackendKind Backend,
    string PrimaryUrl,
    string FallbackNoteRu,
    string FallbackNoteEn,
    string[] RequiredRuntimeIds,
    string[] SignatureFiles,
    bool PreferForRtx20And30Native);

public static class FrameGenCatalog
{
    public const string FeatureTitleRu = "Генерация кадров";
    public const string FeatureTitleEn = "Frame Generation";

    public static readonly RuntimePackSpec[] Runtimes =
    [
        new RuntimePackSpec(
            "streamline_2x",
            "NVIDIA Streamline 2.x",
            "streamline_2x",
            ["sl.interposer.dll", "sl.dlss_g.dll", "sl.pcl.dll"]),
        new RuntimePackSpec(
            "fidelityfx_fg",
            "AMD FidelityFX FG",
            "fidelityfx_fg",
            ["amd_fidelityfx_dx12.dll", "amd_fidelityfx_framegeneration_dx12.dll", "amdxcffx64.dll"]),
        new RuntimePackSpec(
            "xess_fg",
            "Intel XeSS FG",
            "xess_fg",
            ["libxess.dll", "libxess_fg.dll"]),
        new RuntimePackSpec(
            "reframework",
            "REFramework (RE Engine)",
            "reframework",
            ["dinput8.dll"])
    ];

    public static readonly FrameGenPackageSpec[] Packages =
    [
        new FrameGenPackageSpec(
            "mfg_unlocker",
            "Universal MFG Unlocker",
            ModSourcePolicy.DirectGitHub,
            FrameGenBackendKind.NativeDlssG,
            "https://github.com",
            "Нативный конвейер DLSS-G для RTX 20 и RTX 30",
            "Native DLSS-G pipeline for RTX 20 and RTX 30",
            ["streamline_2x"],
            ["MFGUnlocker.dll", "version.dll", "winmm.dll"],
            true),
        new FrameGenPackageSpec(
            "dlssg_sm86",
            "DLSSG SM86",
            ModSourcePolicy.DirectGitHub,
            FrameGenBackendKind.NativeDlssG,
            "https://github.com",
            "Нативный DLSS-G для архитектуры Ampere (RTX 30)",
            "Native DLSS-G for Ampere GPUs (RTX 30)",
            ["streamline_2x"],
            ["nvngx_dlssg.dll"],
            true),
        new FrameGenPackageSpec(
            "optiscaler_nukem",
            "OptiScaler + dlssg-to-fsr3",
            ModSourcePolicy.DirectGitHub,
            FrameGenBackendKind.Fsr3FrameGen,
            "https://github.com",
            "Требуются актуальные библиотеки Streamline и FidelityFX или XeSS",
            "Requires up-to-date Streamline and FidelityFX or XeSS libraries",
            ["streamline_2x", "fidelityfx_fg"],
            ["OptiScaler.dll", "dlssg_to_fsr3_amd_is_better.dll"],
            false),
        new FrameGenPackageSpec(
            "dlss_enabler_nexus",
            "DLSS Enabler 4.x",
            ModSourcePolicy.NexusWatchOnly,
            FrameGenBackendKind.Fsr3FrameGen,
            "https://nexusmods.com",
            "Актуальная ветка выходит на Nexus Mods; релизы на GitHub устарели",
            "Current builds ship on Nexus Mods; GitHub releases are outdated",
            ["streamline_2x", "fidelityfx_fg"],
            ["nvngx.dll", "dlssg_to_fsr3_amd_is_better.dll"],
            false)
    ];

    public static string GetRuntimeDirectory(string modsRootDir, string runtimeId) =>
        Path.Combine(modsRootDir, "_runtimes", runtimeId);
}