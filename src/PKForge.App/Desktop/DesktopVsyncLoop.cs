using System.Diagnostics;
using Avalonia.Controls;

namespace PKForge.App.Services;

/// <summary>
/// Desktop version of the display-paced loop in Services/VsyncLoop.cs: one step per frame the
/// compositor asks for, on the UI thread, told the real time since the last one.
/// </summary>
public sealed class VsyncLoop(Func<float, bool> step)
{
    private long _last;
    private bool _posted;

    public bool IsRunning { get; private set; }

    public void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        _last = Stopwatch.GetTimestamp();
        Post();
    }

    public void Stop() => IsRunning = false;

    private void Post()
    {
        // One callback per frame, even when a step stops and restarts the loop.
        if (_posted) return;
        _posted = true;
        if (DesktopWindow.Current is TopLevel top) top.RequestAnimationFrame(_ => DoFrame());
        else Avalonia.Threading.DispatcherTimer.RunOnce(DoFrame, TimeSpan.FromMilliseconds(16));
    }

    private void DoFrame()
    {
        _posted = false;
        if (!IsRunning) return;
        var now = Stopwatch.GetTimestamp();
        var elapsed = Math.Clamp((float)Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds, 0.1f, 50f);
        _last = now;
        bool more;
        try { more = step(elapsed); }
        catch (Exception error)
        {
            IsRunning = false;
            AppLog.Error("frame", "An animation step failed; it was stopped", error);
            return;
        }
        if (!IsRunning) return; // the step stopped it
        if (more) Post();
        else IsRunning = false;
    }
}
