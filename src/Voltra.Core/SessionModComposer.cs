using System.Collections;

namespace Voltra.Core;

// Запись об одном файле, который программа добавила или временно подменила на время игры.
public sealed class SessionOverlayEntry
{
    public string TargetPath { get; set; } = string.Empty;
    public string BackupPath { get; set; } = string.Empty;
    public bool WasOriginalPresent { get; set; }
}

// Список всех временных правок в папке игры, чтобы вернуть всё обратно после выхода.
public sealed class SessionOverlayManifest
{
    public string GameDir { get; set; } = string.Empty;
    public string PackageId { get; set; } = string.Empty;
    public SessionOverlayEntry[] Entries { get; set; } = [];
}

// Временная укладка файлов модов в папку игры и чистая уборка после завершения сессии.
public static class SessionModComposer
{
    // Копирует нужные файлы в папку игры и заранее прячет родные DLL, если они там уже были.
    public static SessionOverlayManifest ApplyFiles(
        string gameDir,
        string packageId,
        string[] sourceFiles,
        string[] relativeTargets)
    {
        ArrayList entries = new();
        string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        string backupRoot = Path.Combine(StoragePaths.SnapshotsDir, $"mod_{stamp}");

        int count = Math.Min(sourceFiles.Length, relativeTargets.Length);
        for (int i = 0; i != count; i++)
        {
            string src = sourceFiles[i];
            string rel = relativeTargets[i].TrimStart('\\', '/');
            if (!File.Exists(src) || rel.Length == 0)
                continue;

            string dst = Path.Combine(gameDir, rel);
            string? dstParent = Path.GetDirectoryName(dst);
            if (!string.IsNullOrEmpty(dstParent))
                Directory.CreateDirectory(dstParent);

            bool existed = File.Exists(dst);
            string backupPath = string.Empty;
            if (existed)
            {
                backupPath = Path.Combine(backupRoot, rel);
                string? backupParent = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrEmpty(backupParent))
                    Directory.CreateDirectory(backupParent);

                File.Copy(dst, backupPath, overwrite: true);
            }

            File.Copy(src, dst, overwrite: true);
            entries.Add(new SessionOverlayEntry
            {
                TargetPath = dst,
                BackupPath = backupPath,
                WasOriginalPresent = existed
            });
        }

        SessionOverlayManifest manifest = new()
        {
            GameDir = gameDir,
            PackageId = packageId,
            Entries = (SessionOverlayEntry[])entries.ToArray(typeof(SessionOverlayEntry))
        };

        JsonStore.WriteAtomic(StoragePaths.ModOverlayLockFile, manifest);
        return manifest;
    }

    // Проверяет, не остались ли временные файлы от прошлой игры, удаляет новые и возвращает родные.
    public static bool RestorePendingOverlayIfAny(int initialDelayMs = 3500)
    {
        if (!File.Exists(StoragePaths.ModOverlayLockFile))
            return true;

        SessionOverlayManifest? manifest = JsonStore.ReadOrDefault<SessionOverlayManifest?>(
            StoragePaths.ModOverlayLockFile,
            static () => null);

        if (manifest is null)
        {
            TryDeleteFile(StoragePaths.ModOverlayLockFile);
            return true;
        }

        if (initialDelayMs != 0)
            Thread.Sleep(initialDelayMs);

        bool allClean = true;
        foreach (SessionOverlayEntry entry in manifest.Entries)
        {
            if (entry.WasOriginalPresent && File.Exists(entry.BackupPath))
            {
                if (!TryCopyWithRetry(entry.BackupPath, entry.TargetPath))
                    allClean = false;
            }
            else if (!entry.WasOriginalPresent && File.Exists(entry.TargetPath))
            {
                if (!TryDeleteWithRetry(entry.TargetPath))
                    allClean = false;
            }
        }

        if (allClean)
            TryDeleteFile(StoragePaths.ModOverlayLockFile);

        return allClean;
    }

    // Пробует вернуть сохранённый файл до трёх раз, если игра ещё не успела отпустить его.
    private static bool TryCopyWithRetry(string source, string target)
    {
        for (int attempt = 0; attempt != 3; attempt++)
        {
            try
            {
                File.Copy(source, target, overwrite: true);
                return true;
            }
            catch
            {
                Thread.Sleep(1000);
            }
        }

        return false;
    }

    // Пробует удалить добавленный файл до трёх раз с небольшой паузой между попытками.
    private static bool TryDeleteWithRetry(string target)
    {
        for (int attempt = 0; attempt != 3; attempt++)
        {
            try
            {
                File.Delete(target);
                return true;
            }
            catch
            {
                Thread.Sleep(1000);
            }
        }

        return false;
    }

    // Тихо убирает служебный файл блокировки, если он ещё лежит на диске.
    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
        }
    }
}