using PKForge.App.Services;
using PKForge.App.Views;
using PKForge.Domain;

// Home-screen widgets are Android's. Linux has none: nothing is ever placed, and the few screens
// that mention them say so.
namespace PKForge.App
{
    public sealed record LastSave(string DocumentId, string Name);

    public static class HomeWidgetStore
    {
        public static LastSave? Last => null;
        public static HomeWidgetSettings Settings => new();
    }

    public static class HomeWidgets
    {
        public static bool HasAny(HomeWidgetKind kind) => false;
        public static Task CaptureOpenSaveAsync() => Task.CompletedTask;
        public static PartnerChoice? PartnerFrom(byte[] data, string? format, string origin, Guid? bankId, string? documentId) => null;
        public static Task SetPartnerAsync(PartnerChoice? partner) => Task.CompletedTask;
    }

    public static class PokeparkWidgetPublisher
    {
        public static bool HasActiveWidgets() => false;
        public static Task RefreshAsync(TimeSpan wait, bool always = false) => Task.CompletedTask;
    }
}

namespace PKForge.App.Views
{
    public enum HomeWidgetTab { Pokepark, Walker, Partner, Egg }

    public static class WidgetMenu
    {
        public static Task<bool> ShowAsync(Grid host, HomeWidgetTab start) =>
            PadMenu.ConfirmAsync(host, "Home-screen widgets", "Widgets live on Android's home screen. There are none on the Steam Deck.", "OK");

        public static Task<bool> OfferOnceAsync(Grid host, HomeWidgetKind kind, string line) => Task.FromResult(true);
    }

    /// <summary>The widgets' part of the settings in touch mode: empty here.</summary>
    internal sealed class WidgetSheet
    {
        public WidgetSheet(Grid host, HomeWidgetTab tab, Action redraw, Func<Func<Task>, Task> run, Action leaves) { }
        public void Wake() { }
        public void Rest() { }
        public void Free() { }
        public void Paint(TouchArt a, float x, bool tabs) { }
    }

    internal static class PartnerOverlay
    {
        public static Task ChooseAsync(Grid host, PartnerChoice partner, ISpriteService sprites, Action<string> say) => Task.CompletedTask;
    }
}
