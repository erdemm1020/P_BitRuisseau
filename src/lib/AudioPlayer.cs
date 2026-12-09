using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;

class AudioPlayer : IDisposable
{
    private MiniAudioEngine? engine;
    private AudioPlaybackDevice? device;
    private SoundPlayer? player;
    private AssetDataProvider? provider;

    public string? CurrentPath { get; private set; }
    public bool IsPlaying => player?.State == PlaybackState.Playing;
    public bool IsPaused => player?.State == PlaybackState.Paused;

    public bool TryPlay(string path, out string? error)
    {
        error = null;

        // arret du morceau precedent
        Stop();

        try
        {
            // on crée le moteur audio seulement la première fois
            if (engine == null)
            {
                engine = new MiniAudioEngine();
            }

            // pareil pour le périphérique de sortie
            if (device == null)
            {
                device = engine.InitializePlaybackDevice(null, AudioFormat.Cd);
            }
            device.Start();

            // on charge le fichier et on le joue
            provider = new AssetDataProvider(engine, path);
            player = new SoundPlayer(engine, AudioFormat.Cd, provider);
            device.MasterMixer.AddComponent(player);
            player.Play();

            return true;
        }
        catch (Exception ex)
        {
            // si ça plante, on nettoie et on renvoie le message d'erreur
            Stop();
            error = ex.Message;
            return false;
        }
    }

    public void Pause() => player?.Pause();
    public void Resume() => player?.Play();

    public void Stop()
    {
        if (player is not null) device?.MasterMixer.RemoveComponent(player);
        player?.Stop();
        player?.Dispose();
        provider?.Dispose();
        player = null;
        provider = null;
        CurrentPath = null;
    }

    public void Dispose()
    {
        Stop();
        device?.Dispose();
        engine?.Dispose();
        device = null;
        engine = null;
    }

}