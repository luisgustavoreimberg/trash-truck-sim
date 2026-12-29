using Godot;

namespace TrashTruck.Game;

/// <summary>Plays the engine of one truck.</summary>
public partial class EngineSound : AudioStreamPlayer
{
    /// <summary>
    /// In s. Covers a slow frame without a gap, at the cost of the sound lagging that much. Godot rounds the buffer
    /// up to a power of two in frames, here 4096 (0.19 s). Half of that left audible gaps while driving.
    /// </summary>
    private const float BufferLength = 0.12f;

    private readonly EngineSynth _synth = new();
    private AudioStreamGeneratorPlayback _playback = null!;

    public Truck? Truck { get; set; }

    public override void _Ready()
    {
        Stream = new AudioStreamGenerator { MixRate = EngineSynth.SampleRate, BufferLength = BufferLength };
        Play();
        _playback = (AudioStreamGeneratorPlayback)GetStreamPlayback();
    }

    public override void _Process(double delta)
    {
        if (Truck is null) return;
        var frames = new Vector2[_playback.GetFramesAvailable()];
        for (var i = 0; i < frames.Length; i++)
            frames[i] = Vector2.One * _synth.Next(Truck.Powertrain.EngineRpm, Truck.Powertrain.EngineLoad);
        _playback.PushBuffer(frames);
    }
}
