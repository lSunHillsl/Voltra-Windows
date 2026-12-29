using System;
using System.Windows.Forms;

namespace Voltra.UI;

public static class TrayGuard
{
    private static NotifyIcon? _active;
    private static bool _exitHooked;

    public static void Register(NotifyIcon icon)
    {
        if (!_exitHooked)
        {
            _exitHooked = true;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Release();
        }
        if (_active is not null && !ReferenceEquals(_active, icon))
        {
            try { _active.Visible = false; _active.Dispose(); } catch { }
        }
        _active = icon;
    }

    public static void Release()
    {
        if (_active is null) return;
        try { _active.Visible = false; _active.Dispose(); } catch { }
        _active = null;
    }
}