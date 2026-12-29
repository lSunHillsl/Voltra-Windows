using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Voltra.Core;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Clipboard = System.Windows.Clipboard;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Voltra.UI;

public static class Step188UiHelpers
{
    // Собирает список игр из кэша: сначала Избранное, затем остальные по алфавиту.
    public static IReadOnlyList<InstalledGameEntry> GetHomeGamesList(VoltraSettings settings)
    {
        var favs = new HashSet<string>(
            settings.Favorites.Select(f => f.NormalizedExePath),
            StringComparer.OrdinalIgnoreCase);
        var hidden = new HashSet<string>(settings.HiddenGames, StringComparer.OrdinalIgnoreCase);

                var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pr in System.Diagnostics.Process.GetProcesses())
        {
            try { if (!string.IsNullOrEmpty(pr.ProcessName)) running.Add(pr.ProcessName); }
            catch { }
            finally { pr.Dispose(); }
        }

        return GameLibraryScanner.GetCached()
            .Where(g => !hidden.Contains(g.ExePath) && !hidden.Contains(g.Name))
            .OrderByDescending(g =>
            {
                string key = SessionLaunchFlow.NormalizeProcessKey(g.ExePath);
                return key.Length != 0 && running.Contains(key);
            })
            .ThenByDescending(g => favs.Contains(g.ExePath))
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // Готовит короткую строку со свежим замером FPS для карточки итогов.
    public static string BuildSessionFpsLine(DateTime sessionStartLocal, VoltraSettings settings)
    {
        string? folder = string.IsNullOrWhiteSpace(settings.CustomFpsLogsDir) ? null : settings.CustomFpsLogsDir;
        var fps = FpsLogReader.ReadLatestSince(sessionStartLocal, folder);
        if (fps == null) return string.Empty;
        return $"FPS ({fps.SourceName}): {fps.Average} сред | {fps.Min} мин | {fps.Max} макс | 1% Low: {fps.Low1}";
    }

    // Собирает парный ряд кнопок проверки версии и списка изменений.
    public static StackPanel CreateUpdateButtonsPair(
        string repoSlug,
        ThemePalette palette,
        bool isEnglish,
        Action<string> onStatus)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };

        var checkBtn = new Button
        {
            Content = isEnglish ? "Check version" : "Проверить версию",
            Padding = new Thickness(10, 5, 10, 5)
        };
        checkBtn.Click += async (_, _) =>
        {
            checkBtn.IsEnabled = false;
            try
            {
                var res = await ReleaseFeedClient.CheckLatestAsync(repoSlug, "0.2.0", isEnglish);
                onStatus(res.Message);
            }
            finally
            {
                checkBtn.IsEnabled = true;
            }
        };

        var changesBtn = new Button
        {
            Content = isEnglish ? "Changes" : "Изменения",
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(10, 0, 0, 0)
        };
        changesBtn.Click += (_, _) =>
        {
            new ChangelogWindow(palette, isEnglish)
            {
                Owner = Window.GetWindow(changesBtn)
            }.ShowDialog();
        };

        row.Children.Add(checkBtn);
        row.Children.Add(changesBtn);
        return row;
    }
}