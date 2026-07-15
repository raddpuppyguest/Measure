using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Measure;

internal static class NativeMouse
{
    private const int VK_LBUTTON = 0x01;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(IntPtr hWnd, ref Point lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    public static bool IsLeftButtonDown() => (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;

    public static bool IsWindowForeground(IntPtr windowHandle) => windowHandle != IntPtr.Zero && GetForegroundWindow() == windowHandle;

    public static bool TryGetClientCursorPos(IntPtr windowHandle, out Vector2 clientPos)
    {
        clientPos = default;
        if (windowHandle == IntPtr.Zero || !GetCursorPos(out var point))
            return false;

        if (!ScreenToClient(windowHandle, ref point))
            return false;

        clientPos = new Vector2(point.X, point.Y);
        return true;
    }
}
