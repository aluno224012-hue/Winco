using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace Winco.Platform;

public enum WindowEventKind
{
    Shown,
    Foreground,
    Destroyed
}

public readonly record struct WindowEvent(nint Handle, WindowEventKind Kind);

public sealed class WindowWatcher : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint EventObjectDestroy = 0x8001;
    private const uint EventObjectShow = 0x8002;
    private const uint WineventOutOfContext = 0x0000;
    private const int ObjIdWindow = 0;
    private const int ChildIdSelf = 0;

    private static readonly (uint EventId, WindowEventKind Kind)[] WatchedEvents =
    [
        (EventObjectShow, WindowEventKind.Shown),
        (EventSystemForeground, WindowEventKind.Foreground),
        (EventObjectDestroy, WindowEventKind.Destroyed)
    ];

    private readonly Channel<WindowEvent> _events = Channel.CreateUnbounded<WindowEvent>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private readonly WinEventProc _callback;
    private readonly List<nint> _hooks = [];
    private bool _disposed;

    public WindowWatcher()
    {
        _callback = OnWinEvent;

        try
        {
            foreach ((uint eventId, _) in WatchedEvents)
            {
                nint hook = SetWinEventHook(
                    eventId,
                    eventId,
                    0,
                    _callback,
                    0,
                    0,
                    WineventOutOfContext);

                if (hook == 0)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }

                _hooks.Add(hook);
            }
        }
        catch (Exception installError)
        {
            Exception? cleanupError = UnhookAll();
            _events.Writer.TryComplete(installError);

            if (cleanupError is not null)
            {
                throw new AggregateException(
                    "Could not install all window event hooks or clean up the installed hooks.",
                    installError,
                    cleanupError);
            }

            throw;
        }
    }

    public IAsyncEnumerable<WindowEvent> ReadAllAsync(CancellationToken cancellationToken = default) =>
        _events.Reader.ReadAllAsync(cancellationToken);

    private void OnWinEvent(
        nint hook,
        uint eventId,
        nint hwnd,
        int idObject,
        int idChild,
        uint eventThread,
        uint eventTime)
    {
        if (hwnd == 0 || idObject != ObjIdWindow || idChild != ChildIdSelf)
        {
            return;
        }

        foreach ((uint watchedEvent, WindowEventKind kind) in WatchedEvents)
        {
            if (eventId == watchedEvent)
            {
                _events.Writer.TryWrite(new WindowEvent(hwnd, kind));
                return;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Exception? cleanupError = UnhookAll();
        _events.Writer.TryComplete(cleanupError);

        if (cleanupError is not null)
        {
            throw cleanupError;
        }
    }

    private Exception? UnhookAll()
    {
        List<Exception>? errors = null;

        for (int i = _hooks.Count - 1; i >= 0; i--)
        {
            if (!UnhookWinEvent(_hooks[i]))
            {
                errors ??= [];
                errors.Add(new Win32Exception(Marshal.GetLastWin32Error()));
            }
        }

        _hooks.Clear();
        return errors is null ? null : new AggregateException("Could not remove all window event hooks.", errors);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void WinEventProc(
        nint hook,
        uint eventId,
        nint hwnd,
        int idObject,
        int idChild,
        uint eventThread,
        uint eventTime);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWinEventHook(
        uint eventMin,
        uint eventMax,
        nint winEventProcModule,
        WinEventProc callback,
        uint processId,
        uint threadId,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(nint hook);
}
