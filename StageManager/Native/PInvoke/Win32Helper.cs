using System;
using System.Runtime.InteropServices;

namespace StageManager.Native.PInvoke
{
    public static class Win32Helper
    {
        public static void QuitApplication(IntPtr hwnd)
        {
            Win32.SendNotifyMessage(hwnd, Win32.WM_SYSCOMMAND, Win32.SC_CLOSE, IntPtr.Zero);
        }

        public static bool IsCloaked(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
                return false;

            var hr = Win32.DwmGetWindowAttribute(hwnd, (int)Win32.DwmWindowAttribute.DWMWA_CLOAKED,
                out bool isCloaked, Marshal.SizeOf(typeof(bool)));
            return hr == 0 && isCloaked;
        }

        // Mirrors the shell's representative-window heuristic used by Alt+Tab.
        public static bool IsAppWindow(IntPtr hwnd) => IsAltTabWindow(hwnd);

        public static bool IsAltTabWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !Win32.IsWindowVisible(hwnd) || IsCloaked(hwnd))
                return false;

            var exStyle = Win32.GetWindowExStyleLongPtr(hwnd);
            if (exStyle.HasFlag(Win32.WS_EX.WS_EX_NOACTIVATE) ||
                Win32.GetWindowStyleLongPtr(hwnd).HasFlag(Win32.WS.WS_CHILD))
                return false;

            var isAppWindow = exStyle.HasFlag(Win32.WS_EX.WS_EX_APPWINDOW);
            var isToolWindow = exStyle.HasFlag(Win32.WS_EX.WS_EX_TOOLWINDOW);

            // APPWINDOW makes an owned/tool window independently Alt+Tab-able.
            if (isAppWindow)
                return true;

            if (isToolWindow || Win32.GetWindow(hwnd, Win32.GW.GW_OWNER) != IntPtr.Zero)
                return false;

            // A root-owner group contributes only its visible last-active popup.
            var walk = Win32.GetAncestor(hwnd, Win32.GA.GA_ROOTOWNER);
            if (walk == IntPtr.Zero)
                walk = hwnd;

            while (true)
            {
                var popup = Win32.GetLastActivePopup(walk);
                if (popup == IntPtr.Zero || popup == walk || Win32.IsWindowVisible(popup))
                    break;

                walk = popup;
            }

            return walk == hwnd;
        }

        public static void ForceForegroundWindow(IntPtr hWnd)
        {
            FocusStealer.Steal(hWnd);
        }
    }
}