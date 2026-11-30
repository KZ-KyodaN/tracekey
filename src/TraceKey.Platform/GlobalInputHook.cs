using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TraceKey.Platform;

/// <summary>
/// Global low-level Windows keyboard and mouse hook for low-latency gesture activation
/// and cursor/pen tracking without blocking normal OS input.
/// </summary>
public sealed class GlobalInputHook : IDisposable
{
    private readonly Win32Native.LowLevelProc _keyboardProc;
    private readonly Win32Native.LowLevelProc _mouseProc;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private IntPtr _mouseHookId = IntPtr.Zero;
    private bool _isActivationKeyDown;
    private bool _disposed;

    public GlobalInputHook()
    {
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
    }

    public int ActivationVirtualKey { get; set; } = 0xA5; // VK_RMENU (Right Alt)
    public int EmergencyCancelVirtualKey { get; set; } = 0x1B; // VK_ESCAPE
    public bool IsEnabled { get; set; } = true;
    public bool SuppressActivationKey { get; set; } = true;

    public event Action? ActivationKeyDown;
    public event Action? ActivationKeyUp;
    public event Action? EmergencyCancelPressed;
    public event Action<int, int>? MouseMoved;
    public event Action<int, int>? LeftButtonDown;
    public event Action<int, int>? LeftButtonUp;

    public void Install()
    {
        if (_keyboardHookId != IntPtr.Zero) return;

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr moduleHandle = Win32Native.GetModuleHandle(curModule?.ModuleName);

        _keyboardHookId = Win32Native.SetWindowsHookEx(
            Win32Native.WH_KEYBOARD_LL, _keyboardProc, moduleHandle, 0);

        _mouseHookId = Win32Native.SetWindowsHookEx(
            Win32Native.WH_MOUSE_LL, _mouseProc, moduleHandle, 0);
    }

    public void Uninstall()
    {
        if (_keyboardHookId != IntPtr.Zero)
        {
            Win32Native.UnhookWindowsHookEx(_keyboardHookId);
            _keyboardHookId = IntPtr.Zero;
        }

        if (_mouseHookId != IntPtr.Zero)
        {
            Win32Native.UnhookWindowsHookEx(_mouseHookId);
            _mouseHookId = IntPtr.Zero;
        }

        _isActivationKeyDown = false;
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsEnabled)
        {
            var kbd = Marshal.PtrToStructure<Win32Native.KBDLLHOOKSTRUCT>(lParam);
            int msg = wParam.ToInt32();
            bool isDown = msg == Win32Native.WM_KEYDOWN || msg == Win32Native.WM_SYSKEYDOWN;
            bool isUp = msg == Win32Native.WM_KEYUP || msg == Win32Native.WM_SYSKEYUP;
            int vk = (int)kbd.vkCode;

            if (vk == EmergencyCancelVirtualKey && isDown && _isActivationKeyDown)
            {
                _isActivationKeyDown = false;
                EmergencyCancelPressed?.Invoke();
            }
            else if (vk == ActivationVirtualKey)
            {
                if (isDown)
                {
                    if (!_isActivationKeyDown)
                    {
                        _isActivationKeyDown = true;
                        ActivationKeyDown?.Invoke();
                    }
                    if (SuppressActivationKey)
                        return (IntPtr)1;
                }
                else if (isUp)
                {
                    if (_isActivationKeyDown)
                    {
                        _isActivationKeyDown = false;
                        ActivationKeyUp?.Invoke();
                    }
                    if (SuppressActivationKey)
                        return (IntPtr)1;
                }
            }
        }

        return Win32Native.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsEnabled)
        {
            var mouse = Marshal.PtrToStructure<Win32Native.MSLLHOOKSTRUCT>(lParam);
            int msg = wParam.ToInt32();

            switch (msg)
            {
                case Win32Native.WM_MOUSEMOVE:
                    MouseMoved?.Invoke(mouse.pt.X, mouse.pt.Y);
                    break;
                case Win32Native.WM_LBUTTONDOWN:
                    LeftButtonDown?.Invoke(mouse.pt.X, mouse.pt.Y);
                    break;
                case Win32Native.WM_LBUTTONUP:
                    LeftButtonUp?.Invoke(mouse.pt.X, mouse.pt.Y);
                    break;
            }
        }

        return Win32Native.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Uninstall();
        GC.SuppressFinalize(this);
    }
}
