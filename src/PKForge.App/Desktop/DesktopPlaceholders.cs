using PKForge.Domain;

namespace PKForge.App
{
    /// <summary>Single-screen devices (Steam Deck, Legion Go): there is never a lower screen.</summary>
    public sealed class AndroidSecondaryDisplayHost : ISecondaryDisplayHost
    {
        public bool IsAvailable => false;
        public void ShowSoon() { }
        public ValueTask ShowAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
        public ValueTask DismissAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }

    /// <summary>What shared code asks of Android's current activity; there is none here.</summary>
    internal static class Platform
    {
        internal sealed class Activity
        {
            public void MoveTaskToBack(bool nonRoot) { }
        }

        public static Activity? CurrentActivity => null;
    }
}

// Shared code also catches Android's own exception types beside the .NET ones. They are never
// thrown here; the names exist so those files compile as they are.
namespace Java.Lang
{
    internal sealed class Exception : System.Exception;
}

namespace Java.IO
{
    internal sealed class IOException : System.Exception;
}
