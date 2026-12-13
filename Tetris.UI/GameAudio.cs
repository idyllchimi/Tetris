using System.Windows.Media;

namespace Tetris.UI;

// 三个独立播放器允许落定声、消行声和配乐同时播放。
internal sealed class GameAudio : IDisposable
{
    private readonly MediaPlayer _music = Open("Orbit.wav", 0.38);
    private readonly MediaPlayer _lock = Open("Lock.wav", 0.75);
    private readonly MediaPlayer _clear = Open("Clear.wav", 0.70);
    private bool _playing;

    public GameAudio()
    {
        _music.MediaEnded += (_, _) =>
        {
            if (_playing)
                Restart(_music);
        };
    }

    private static MediaPlayer Open(string file, double volume)
    {
        var player = new MediaPlayer { Volume = volume };
        player.MediaFailed += (_, _) =>
            System.Diagnostics.Debug.WriteLine($"无法播放音频文件 {file}。");
        string path = Path.Combine(AppContext.BaseDirectory, "Audio", file);
        if (File.Exists(path))
            player.Open(new Uri(path));
        return player;
    }

    private static void Restart(MediaPlayer player)
    {
        player.Position = TimeSpan.Zero;
        player.Play();
    }

    public bool Muted
    {
        get => _music.IsMuted;
        set => _music.IsMuted = _lock.IsMuted = _clear.IsMuted = value;
    }

    public void Start(params GameEngine[] engines)
    {
        _lock.Stop();
        _clear.Stop();
        foreach (var engine in engines)
        {
            engine.OnPieceLocked += PlayEffects;
            engine.OnBoardCleared += () => Restart(_clear);
        }
        _playing = true;
        Restart(_music);
    }

    private void PlayEffects(int lines)
    {
        Restart(_lock);
        if (lines > 0)
            Restart(_clear);
    }

    public void SetPaused(bool paused)
    {
        _playing = !paused;
        if (paused)
            _music.Pause();
        else
            _music.Play();
    }

    // 让最后一次落定和消行提示自然播完。
    public void StopMusic()
    {
        _playing = false;
        _music.Stop();
    }

    public void Dispose()
    {
        _playing = false;
        _music.Close();
        _lock.Close();
        _clear.Close();
    }
}
