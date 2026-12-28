namespace PKForge.App.Views;

public sealed partial class HomePage
{
    internal Grid HostGrid => _hostGrid;

    // Avalonia draws no focus state of its own on these views.
    private static void BlockNativeFocus(View view) { }

    /// <summary>The same tap / long-press split as Android's, from MAUI pointer events (mouse or touch).</summary>
    private static void AttachPress(View view, Action<bool> onPress, Action onTap, Action onLongPress)
    {
        const double slop = 12;
        var timeout = TimeSpan.FromMilliseconds(500);
        var token = 0;
        var pressing = false;
        Point down = default;
        void LetGo()
        {
            if (!pressing) return;
            pressing = false;
            onPress(false);
        }
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, e) =>
        {
            var pressed = ++token;
            pressing = true;
            down = e.GetPosition(view) ?? default;
            onPress(true);
            view.Dispatcher.DispatchDelayed(timeout, () =>
            {
                if (pressed != token || !pressing) return;
                LetGo();
                onLongPress();
            });
        };
        pointer.PointerMoved += (_, e) =>
        {
            if (!pressing || e.GetPosition(view) is not { } at) return;
            if (Math.Abs(at.X - down.X) > slop || Math.Abs(at.Y - down.Y) > slop) LetGo();
        };
        pointer.PointerReleased += (_, _) =>
        {
            token++;
            var tapped = pressing;
            LetGo();
            if (tapped) onTap();
        };
        pointer.PointerExited += (_, _) =>
        {
            token++;
            LetGo();
        };
        view.GestureRecognizers.Add(pointer);
    }

    /// <summary>Where a view stands in the window, in the painted canvas's pixels.</summary>
    private static SkiaSharp.SKRect StageRectOf(IView view, SkiaSharp.SKPointI origin)
    {
        if (view.Handler?.PlatformView is not Avalonia.Controls.Control { IsEffectivelyVisible: true } control
            || control.Bounds.Width <= 0 || Avalonia.Controls.TopLevel.GetTopLevel(control) is not { } top
            || Avalonia.VisualExtensions.TranslatePoint(control, default, top) is not { } at) return SkiaSharp.SKRect.Empty;
        var scale = (float)top.RenderScaling;
        return SkiaSharp.SKRect.Create((float)at.X * scale - origin.X, (float)at.Y * scale - origin.Y,
            (float)control.Bounds.Width * scale, (float)control.Bounds.Height * scale);
    }
}
