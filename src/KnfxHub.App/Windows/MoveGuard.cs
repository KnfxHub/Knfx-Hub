using System.Runtime.InteropServices;

namespace KnfxHub.App.Windows;

/// <summary>
/// Stops a padlocked window from being dragged by hand (2026-11-25).
///
/// Taking "Move" out of a window's menu did not stop every window: the PC
/// game, and some tablets' windows, still moved under the mouse. Windows
/// tells every program when a drag starts and ends on any window: when it
/// is a padlocked one, the drag is cancelled at once, and if the window
/// moved anyway it goes back where it was when the drag began. Knfx-Hub's
/// own placements are no drags, and are left alone.
/// </summary>
internal sealed class MoveGuard : IDisposable
{
    private const uint EventMoveSizeStart = 0x000A;
    private const uint EventMoveSizeEnd = 0x000B;
    private const uint OutOfContext = 0x0000;
    private const uint SkipOwnProcess = 0x0002;
    private const int WindowObject = 0;
    private const uint CancelMode = 0x001F;

    private readonly Func<nint, bool> _isLocked;
    private readonly WinEventProc _callback;
    private readonly nint _hook;
    private readonly Dictionary<nint, Rect> _started = [];

    /// <param name="isLocked">True for a window that must not be dragged; asked on the UI thread.</param>
    public MoveGuard(Func<nint, bool> isLocked)
    {
        _isLocked = isLocked;
        _callback = OnEvent;
        _hook = SetWinEventHook(EventMoveSizeStart, EventMoveSizeEnd, 0, _callback, 0, 0, OutOfContext | SkipOwnProcess);
    }

    private void OnEvent(nint hook, uint kind, nint window, int objectId, int childId, uint thread, uint time)
    {
        if (objectId != WindowObject || window == 0)
        {
            return;
        }

        try
        {
            if (kind == EventMoveSizeStart)
            {
                if (!_isLocked(window))
                {
                    return;
                }

                if (GetWindowRect(window, out var rect))
                {
                    _started[window] = rect;
                }

                // Ends the drag in the window's own program.
                _ = PostMessage(window, CancelMode, 0, 0);
            }
            else if (kind == EventMoveSizeEnd && _started.Remove(window, out var before))
            {
                // Moved anyway: back where the drag began.
                if (GetWindowRect(window, out var now) && !now.Equals(before))
                {
                    _ = SetWindowPos(window, 0, before.Left, before.Top, before.Right - before.Left, before.Bottom - before.Top,
                        NoZOrder | NoActivate);
                }
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // A guard, never a cause of trouble.
        }
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            _ = UnhookWinEvent(_hook);
        }
    }

    private const uint NoZOrder = 0x0004;
    private const uint NoActivate = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Rect(int Left, int Top, int Right, int Bottom);

    private delegate void WinEventProc(nint hook, uint kind, nint window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc callback, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
