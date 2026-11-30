namespace TraceKey.Platform;

/// <summary>
/// Configures Win32 extended window styles so the overlay stays topmost without stealing focus.
/// </summary>
public static class WindowInteropHelperEx
{
    public static void ConfigureOverlayWindow(IntPtr hwnd, bool clickThrough)
    {
        if (hwnd == IntPtr.Zero) return;

        int exStyle = Win32Native.GetWindowLong(hwnd, Win32Native.GWL_EXSTYLE);
        exStyle |= Win32Native.WS_EX_NOACTIVATE | Win32Native.WS_EX_TOOLWINDOW;

        if (clickThrough)
            exStyle |= Win32Native.WS_EX_TRANSPARENT;
        else
            exStyle &= ~Win32Native.WS_EX_TRANSPARENT;

        Win32Native.SetWindowLong(hwnd, Win32Native.GWL_EXSTYLE, exStyle);
    }
}
