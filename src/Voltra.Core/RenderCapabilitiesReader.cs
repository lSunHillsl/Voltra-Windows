using System;
using System.Collections.Generic;
using System.IO;

namespace Voltra.Core;

public sealed class RenderCapabilityRecord
{
    public string GameDir { get; set; } = string.Empty;
    public bool HasUnityPlugins { get; set; }
    public bool HasUnrealNvidiaPlugins { get; set; }
    public bool InGameMenu { get; set; }
    public bool OverlayInsert { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

public static class RenderCapabilitiesReader
{
    public static string CapabilitiesFile => Path.Combine(StoragePaths.AppDataDir, "render_capabilities.json");
    public static string EngineDepsFile => Path.Combine(StoragePaths.AppDataDir, "engine_deps.json");

    // Проверяет плагины Unity и Unreal и сохраняет карточку для повторного подбора.
    public static RenderCapabilityRecord InspectAndSave(string gameExePath, bool hasInGameMenu)
    {
        string dir = Path.GetDirectoryName(gameExePath) ?? string.Empty;
        bool unity = false;
        bool ueNv = false;

        if (dir.Length != 0 && Directory.Exists(dir))
        {
            try
            {
                foreach (string sub in Directory.GetDirectories(dir, "*_Data"))
                    if (Directory.Exists(Path.Combine(sub, "Plugins")))
                        unity = true;
            }
            catch { }

            ueNv = Directory.Exists(Path.Combine(dir, "Engine", "Plugins", "Runtime", "Nvidia"));
        }

        var rec = new RenderCapabilityRecord
        {
            GameDir = dir,
            HasUnityPlugins = unity,
            HasUnrealNvidiaPlugins = ueNv,
            InGameMenu = hasInGameMenu,
            OverlayInsert = !hasInGameMenu,
            UpdatedUtc = DateTime.UtcNow
        };

        var caps = JsonStore.ReadOrDefault(CapabilitiesFile, static () => new Dictionary<string, RenderCapabilityRecord>(StringComparer.OrdinalIgnoreCase));
        var deps = JsonStore.ReadOrDefault(EngineDepsFile, static () => new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase));
        if (dir.Length != 0)
        {
            caps[dir] = rec;
            var found = new List<string>();
            if (unity) found.Add("unity_plugins");
            if (ueNv) found.Add("unreal_nvidia");
            deps[dir] = found.ToArray();
            JsonStore.WriteAtomic(CapabilitiesFile, caps);
            JsonStore.WriteAtomic(EngineDepsFile, deps);
        }
        return rec;
    }
}
