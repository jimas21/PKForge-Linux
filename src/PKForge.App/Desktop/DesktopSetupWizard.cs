using PKForge.App.Services;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace PKForge.App.Views;

/// <summary>The setup over the window on desktop: the last view of Home's own grid instead of a native window's.</summary>
internal sealed partial class SetupWizard
{
    private SKCanvasView? _canvas;
    private FramePacer? _pacer;
    private FingerTracker? _finger;

    private void Attach()
    {
        var host = _home.HostGrid ?? throw new InvalidOperationException("Home is not built yet.");
        if (_canvas is not null && ReferenceEquals(_canvas.Parent, host)) return;
        Detach();
        _canvas = new SKCanvasView { EnableTouchEvents = true, ZIndex = 1000 };
        _canvas.PaintSurface += PaintGuard.Wrap("SetupWizard.Paint", OnPaint);
        _canvas.Touch += TouchGuard.Wrap("SetupWizard.OnTouch", OnTouch);
        _pacer = new FramePacer(new FrameInvalidator(_canvas));
        _finger = new FingerTracker(_pacer.Kick);
        if (host.RowDefinitions.Count > 1) Grid.SetRowSpan(_canvas, host.RowDefinitions.Count);
        if (host.ColumnDefinitions.Count > 1) Grid.SetColumnSpan(_canvas, host.ColumnDefinitions.Count);
        host.Children.Add(_canvas);
        _pacer.Kick();
    }

    private void Detach()
    {
        if (_canvas is not { } canvas) return;
        (canvas.Parent as Grid)?.Children.Remove(canvas);
        canvas.Handler?.DisconnectHandler();
        _canvas = null;
    }

    /// <summary>One of the page's own windows, over the page itself.</summary>
    private async Task AsideAsync(Func<Task> window)
    {
        if (_canvas is { } canvas) canvas.IsVisible = false;
        _router?.Remove(this);
        try { await window(); }
        finally
        {
            if (_canvas is { } back) back.IsVisible = true;
            _router?.Push(this);
            Redraw();
        }
    }

    private void Measure()
    {
        if (_canvas is not { } canvas || _info.Width == 0) return;
        if (_home.MeasureStage(_info, new((int)ScreenEdge.Of(canvas, canvas.CanvasSize.Width).Left, 0))) _pieces++;
    }
}
