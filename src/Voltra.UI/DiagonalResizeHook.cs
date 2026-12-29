using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Clipboard = System.Windows.Clipboard;
namespace Voltra.UI;
internal static class DiagonalResizeHook
{
    private const int WmSizing = 0x0214;
    private const int MinW = 920;
    private const int MinH = 600;
    private static double _aspect = 1.55;
    // Подключает диагональное изменение размера окна с сохранением пропорций.
    internal static void Attach(Window win)
    {
        if (win.ActualWidth > 0 && win.ActualHeight > 0)
            _aspect = win.ActualWidth / win.ActualHeight;
        var src = HwndSource.FromHwnd(new WindowInteropHelper(win).Handle);
        src?.AddHook(WndProc);
    }
    // Блокирует растягивание за прямые грани и держит пропорции при тяге за угол.
    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmSizing || lParam == IntPtr.Zero)
            return IntPtr.Zero;
        int edge = wParam.ToInt32();
        var rc = Marshal.PtrToStructure<WinRect>(lParam);
        if (edge == 1 || edge == 2 || edge == 3 || edge == 6)
        {
            handled = true;
            return new IntPtr(1);
        }
        /* Ограничиваем диагональный рост рабочей областью экрана без панели задач. */ int maxW = (int)SystemParameters.WorkArea.Width; int maxH = (int)SystemParameters.WorkArea.Height; int w = Math.Clamp(rc.Right - rc.Left, MinW, maxW);
        int h = Math.Clamp((int)Math.Round(w / _aspect), MinH, maxH);
        w = Math.Max(MinW, (int)Math.Round(h * _aspect));
        if (edge == 4 || edge == 7) rc.Left = rc.Right - w; else rc.Right = rc.Left + w;
        if (edge == 4 || edge == 5) rc.Top = rc.Bottom - h; else rc.Bottom = rc.Top + h;
        Marshal.StructureToPtr(rc, lParam, true);
        handled = true;
        return new IntPtr(1);
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect { public int Left, Top, Right, Bottom; }
}