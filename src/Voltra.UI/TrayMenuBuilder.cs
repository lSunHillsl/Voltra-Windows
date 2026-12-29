using System;
using System.IO;
using Voltra.Core;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
namespace Voltra.UI;
internal static class TrayMenuBuilder
{
    // Заполняет меню трея и перекрашивает его под активную тему.
    internal static void Populate(App app, System.Windows.Forms.ContextMenuStrip menu)
    {
        bool en = string.Equals(app.Settings.Language, "en", StringComparison.OrdinalIgnoreCase);
        ThemePalette pal = ThemeCatalog.Resolve(app.Settings.ThemeName, app.Settings.WindowOpacityPercent);
        menu.Renderer = new TrayMenuStyler(pal);
        menu.BackColor = TrayMenuStyler.Parse(pal.SurfaceHex);
        menu.ForeColor = TrayMenuStyler.Parse(pal.TextPrimaryHex);
        menu.ShowImageMargin = false;
        menu.Items.Clear();
        InstalledGameEntry? live = null;
        foreach (var g in GameLibraryScanner.GetCached())
        {
            string pn = Path.GetFileNameWithoutExtension(g.ExePath);
            if (pn.Length == 0) continue;
            var found = System.Diagnostics.Process.GetProcessesByName(pn);
            bool alive = found.Length != 0;
            foreach (var pr in found) pr.Dispose();
            if (alive) { live = g; break; }
        }
        if (live is not null)
        {
            var picked = live;
            var att = new System.Windows.Forms.ToolStripMenuItem((en ? "Attach to game: " : "Подключить к игре: ") + picked.Name);
            att.Click += (_, _) => SessionLaunchFlow.LaunchAndWatch(app, picked, string.Empty, false);
            menu.Items.Add(att);
        }
        if (File.Exists(StoragePaths.SessionLockFile))
        {
            var rst = new System.Windows.Forms.ToolStripMenuItem(en ? "Restore normal mode" : "Вернуть обычный режим");
            rst.Click += (_, _) => { SessionLaunchFlow.CancelAndRestore(app, "tray_restore"); };
            menu.Items.Add(rst);
        }
        if (menu.Items.Count != 0) menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        string[] names = en ? ["Home", "Games and mods", "System and memory", "Power and clocks", "Settings", "Contacts"] : ["Главная", "Игры и моды", "Система и память", "Лимиты питания", "Настройки", "Контакты"];
        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            var nav = new System.Windows.Forms.ToolStripMenuItem(names[i]);
            nav.Click += (_, _) => { if (app.MainWindow is MainWindow mw) mw.OpenSectionFromTray(idx); };
            menu.Items.Add(nav);
        }
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        var exit = new System.Windows.Forms.ToolStripMenuItem(en ? "Exit" : "Выход");
        exit.Click += (_, _) => app.Shutdown();
        menu.Items.Add(exit);
    }
}
internal sealed class TrayMenuStyler : System.Windows.Forms.ToolStripProfessionalRenderer
{
    private readonly System.Drawing.Color _bg, _hover, _border, _fg;
    // Настраивает фон, рамку и текст меню трея под активную тему.
    internal TrayMenuStyler(ThemePalette pal) : base(new TrayColors(pal))
    {
        _bg = Parse(pal.SurfaceHex);
        _hover = Parse(pal.AccentHex);
        _border = Parse(pal.BorderHex);
        _fg = Parse(pal.TextPrimaryHex);
    }
    protected override void OnRenderToolStripBackground(System.Windows.Forms.ToolStripRenderEventArgs e) { using var b = new System.Drawing.SolidBrush(_bg); e.Graphics.FillRectangle(b, e.AffectedBounds); }
    protected override void OnRenderToolStripBorder(System.Windows.Forms.ToolStripRenderEventArgs e) { using var p = new System.Drawing.Pen(_border); e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
    protected override void OnRenderMenuItemBackground(System.Windows.Forms.ToolStripItemRenderEventArgs e) { using var b = new System.Drawing.SolidBrush(e.Item.Selected ? System.Drawing.Color.FromArgb(46, _hover) : _bg); e.Graphics.FillRectangle(b, new System.Drawing.Rectangle(System.Drawing.Point.Empty, e.Item.Size)); }
    protected override void OnRenderItemText(System.Windows.Forms.ToolStripItemTextRenderEventArgs e) { e.TextColor = _fg; base.OnRenderItemText(e); }
    internal static System.Drawing.Color Parse(string hex) => System.Drawing.ColorTranslator.FromHtml(hex);
    private sealed class TrayColors(ThemePalette pal) : System.Windows.Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color ImageMarginGradientBegin => Parse(pal.SurfaceHex);
        public override System.Drawing.Color ImageMarginGradientMiddle => Parse(pal.SurfaceHex);
        public override System.Drawing.Color ImageMarginGradientEnd => Parse(pal.SurfaceHex);
        public override System.Drawing.Color MenuBorder => Parse(pal.BorderHex);
    }
}
