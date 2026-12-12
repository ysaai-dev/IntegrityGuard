using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace IntegrityGuard.Desktop.Helpers;

internal static class WindowResizeHelper
{
    private const int WmSysCommand = 0x112;
    private const int ScSize = 0xF000;
    private const int WmszBottomRight = 8;

    public static void BeginBottomRightResize(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return;
        }

        SendMessage(handle, WmSysCommand, (IntPtr)(ScSize + WmszBottomRight), IntPtr.Zero);
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
