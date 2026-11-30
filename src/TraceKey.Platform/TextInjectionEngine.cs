using System.Runtime.InteropServices;

namespace TraceKey.Platform;

/// <summary>
/// Injects recognized Unicode text into the currently focused Windows application
/// using Win32 SendInput with KEYEVENTF_UNICODE (layout-independent, supports EN/RU).
/// </summary>
public sealed class TextInjectionEngine
{
    public void InjectText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        var inputs = new List<Win32Native.INPUT>(text.Length * 2);
        foreach (char ch in text)
        {
            inputs.Add(new Win32Native.INPUT
            {
                type = Win32Native.INPUT_KEYBOARD,
                u = new Win32Native.INPUTUNION
                {
                    ki = new Win32Native.KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = ch,
                        dwFlags = Win32Native.KEYEVENTF_UNICODE,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            });

            inputs.Add(new Win32Native.INPUT
            {
                type = Win32Native.INPUT_KEYBOARD,
                u = new Win32Native.INPUTUNION
                {
                    ki = new Win32Native.KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = ch,
                        dwFlags = Win32Native.KEYEVENTF_UNICODE | Win32Native.KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            });
        }

        Win32Native.SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<Win32Native.INPUT>());
    }
}
