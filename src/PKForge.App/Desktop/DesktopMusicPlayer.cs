using PKForge.Domain;

namespace PKForge.App.Platforms.Android;

/// <summary>
/// Desktop has no audio yet: nothing plays, and what the player sets is kept. It carries the
/// Android player's name so the shared code that asks for it stays exactly as PKForge ships it.
/// </summary>
public sealed class MusicPlayer : IMusicPlayer
{
    public string? LastError => null;

    public IReadOnlyList<MusicTrack> Library => [];
    public bool IsPlaying => false;
    public bool IsOn => false;
    public bool IsSilent => true;
    public MusicTrack? Current => null;
    public MusicOrder Order => MusicOrder.InOrder;
    public MusicPlace Place { get; private set; }
    public bool CanSkip => false;
    public bool Autostart => false;
    public int Volume { get; private set; } = 100;

    public int Add(IReadOnlyList<PickedDocument> documents) => 0;
    public void Clear() { }
    public void Play() { }
    public void Pause() { }
    public void Skip() { }
    public void SetOrder(MusicOrder order) { }
    public void SetAutostart(bool on) { }
    public MusicSource SourceFor(MusicPlace place) => MusicSource.Default;
    public void SetSource(MusicPlace place, MusicSource source) { }
    public void EnterPlace(MusicPlace place) => Place = place;
    public void SetVolume(int volume) => Volume = Math.Clamp(volume, 0, 100);

    public void MaybeAutostart() { }
    public void PauseForBackground() { }
    public void ResumeFromBackground() { }
    public void StepBack(bool back) { }
}
