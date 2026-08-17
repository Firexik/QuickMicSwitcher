using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace QuickMicSwitcher;

// Without this guard, launching a second process (e.g. from a Start Menu shortcut while the
// app is already minimized to the tray) leaves the earlier process running with a stale, in-memory
// copy of the settings. Because RegisterHotKey grants a given modifier+key combo to only one
// window system-wide, the two processes fight over the same global hotkeys: whichever process
// registered a combo first keeps it, even after the combo is changed in the other (visible) one.
// See issue #53 (Win32 error 1409 / ERROR_HOTKEY_ALREADY_REGISTERED in the app log).
internal static class SingleInstanceGuard
{
    private const string MutexName = "QuickMicSwitcher-SingleInstance-72a4da0d-7d65-4516-9dfb-ac5420cb227c";
    private const int HwndBroadcast = 0xFFFF;

    public static readonly int ShowMainWindowMessage =
        RegisterWindowMessage("QuickMicSwitcher_ShowMainWindow_72a4da0d-7d65-4516-9dfb-ac5420cb227c");

    private static Mutex? _mutex;

    public static bool TryAcquire()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        return createdNew;
    }

    public static void Release()
    {
        if (_mutex == null)
        {
            return;
        }

        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // This instance never owned the mutex (TryAcquire returned false); nothing to release.
        }
        finally
        {
            _mutex.Dispose();
            _mutex = null;
        }
    }

    public static void NotifyExistingInstance()
    {
        PostMessage(HwndBroadcast, ShowMainWindowMessage, IntPtr.Zero, IntPtr.Zero);
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string message);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(int hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
