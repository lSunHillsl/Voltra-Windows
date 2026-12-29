using System;
using System.Windows;

namespace Voltra.UI;

public sealed class SessionStatusWindow : Window
{
    // Отключено как всплывающее окно: статус сессии показывается в верхнем блоке Главной.
    public SessionStatusWindow(string gameName, bool isEn, Action onCancel)
    {
        Width = 0;
        Height = 0;
        Opacity = 0;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        Loaded += (_, _) => Close();
    }
}