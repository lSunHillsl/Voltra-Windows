namespace Voltra.Core;

public sealed class ThemePalette
{
    public string Name { get; set; } = "Dark Cyan";
    public string WindowBackgroundHex { get; set; } = "#10161D";
    public string SurfaceHex { get; set; } = "#151E27";
    public string SidebarHex { get; set; } = "#0C1117";
    public string AccentHex { get; set; } = "#38D9F5";
    public string TextPrimaryHex { get; set; } = "#E6EDF3";
    public string TextMutedHex { get; set; } = "#8A9099";
    public string BorderHex { get; set; } = "#243444";
    public int OpacityPercent { get; set; } = 94;
}

public sealed class CustomThemesStore
{
    public ThemePalette Custom { get; set; } = new()
    {
        Name = "Custom",
        WindowBackgroundHex = "#10161D",
        SurfaceHex = "#151E27",
        SidebarHex = "#0C1117",
        AccentHex = "#38D9F5",
        TextPrimaryHex = "#E6EDF3",
        TextMutedHex = "#8A9099",
        BorderHex = "#243444",
        OpacityPercent = 92
    };
}

public static class ThemeCatalog
{
    public const int MinOpacityPercent = 75;
    public const int MaxOpacityPercent = 100;

    public static readonly ThemePalette[] BuiltIn =
    [
        new ThemePalette
        {
            Name = "Dark Cyan",
            WindowBackgroundHex = "#10161D",
            SurfaceHex = "#151E27",
            SidebarHex = "#0C1117",
            AccentHex = "#38D9F5",
            TextPrimaryHex = "#E6EDF3",
            TextMutedHex = "#8A9099",
            BorderHex = "#243444",
            OpacityPercent = 94
        },
        new ThemePalette
        {
            Name = "Dark Emerald",
            WindowBackgroundHex = "#0F1715",
            SurfaceHex = "#15211E",
            SidebarHex = "#0B1210",
            AccentHex = "#2ED6A1",
            TextPrimaryHex = "#E7F2EE",
            TextMutedHex = "#8A9994",
            BorderHex = "#233A34",
            OpacityPercent = 94
        },
        new ThemePalette
        {
            Name = "AMOLED",
            WindowBackgroundHex = "#050709",
            SurfaceHex = "#0D1116",
            SidebarHex = "#040507",
            AccentHex = "#38D9F5",
            TextPrimaryHex = "#F0F6FC",
            TextMutedHex = "#8A9099",
            BorderHex = "#1F2933",
            OpacityPercent = 98
        },
        new ThemePalette
        {
            Name = "Light Clean",
            WindowBackgroundHex = "#EEF2F6",
            SurfaceHex = "#FFFFFF",
            SidebarHex = "#E2E8F0",
            AccentHex = "#0B7285",
            TextPrimaryHex = "#18222C",
            TextMutedHex = "#5A6572",
            BorderHex = "#CBD5E1",
            OpacityPercent = 96
        }
    ];

    public static ThemePalette Resolve(string? themeName, int opacityPercent)
    {
        int clampedOpacity = Math.Clamp(opacityPercent, MinOpacityPercent, MaxOpacityPercent);

        if ((string.Equals(themeName, "Custom", StringComparison.OrdinalIgnoreCase) || string.Equals(themeName, "Своя (Custom)", StringComparison.OrdinalIgnoreCase)))
        {
            CustomThemesStore store = JsonStore.ReadOrDefault(
                StoragePaths.ThemesFile,
                static () => new CustomThemesStore());
            ThemePalette custom = store.Custom;
            custom.Name = "Custom";
            custom.OpacityPercent = clampedOpacity;
            return custom;
        }

        foreach (ThemePalette item in BuiltIn)
        {
            if (string.Equals(item.Name, themeName, StringComparison.OrdinalIgnoreCase))
            {
                return new ThemePalette
                {
                    Name = item.Name,
                    WindowBackgroundHex = item.WindowBackgroundHex,
                    SurfaceHex = item.SurfaceHex,
                    SidebarHex = item.SidebarHex,
                    AccentHex = item.AccentHex,
                    TextPrimaryHex = item.TextPrimaryHex,
                    TextMutedHex = item.TextMutedHex,
                    BorderHex = item.BorderHex,
                    OpacityPercent = clampedOpacity
                };
            }
        }

        ThemePalette fallback = BuiltIn[0];
        return new ThemePalette
        {
            Name = fallback.Name,
            WindowBackgroundHex = fallback.WindowBackgroundHex,
            SurfaceHex = fallback.SurfaceHex,
            SidebarHex = fallback.SidebarHex,
            AccentHex = fallback.AccentHex,
            TextPrimaryHex = fallback.TextPrimaryHex,
            TextMutedHex = fallback.TextMutedHex,
            BorderHex = fallback.BorderHex,
            OpacityPercent = clampedOpacity
        };
    }

    public static void SaveCustom(ThemePalette palette)
    {
        palette.Name = "Custom";
        palette.OpacityPercent = Math.Clamp(palette.OpacityPercent, MinOpacityPercent, MaxOpacityPercent);
        JsonStore.WriteAtomic(StoragePaths.ThemesFile, new CustomThemesStore { Custom = palette });
    }
}