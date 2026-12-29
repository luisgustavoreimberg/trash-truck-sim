using System;
using System.Collections.Generic;
using System.Linq;

namespace TrashTruck.Game;

/// <summary>Engine sound rendered without an audio device, with the measurements the scenarios need.</summary>
public sealed class EngineAudio(float[] samples)
{
    private const int SampleRate = 22050;

    public float Loudness => MathF.Sqrt(samples.Average(s => s * s));
    public float Peak => samples.Max(MathF.Abs);

    /// <summary>Sharpest bend of the waveform. A click shows up as a bend the steady sound never has.</summary>
    public float SharpestBend => Enumerable.Range(1, samples.Length - 2)
        .Max(i => MathF.Abs(samples[i - 1] - 2 * samples[i] + samples[i + 1]));

    /// <summary>Strongest repetition rate between 15 and 150 Hz.</summary>
    public float Pitch
    {
        get
        {
            var lags = Enumerable.Range(SampleRate / 150, SampleRate / 15 - SampleRate / 150).ToArray();
            var scores = lags.Select(Similarity).ToArray();
            var threshold = scores.Max() * 0.9f;
            var i = Array.FindIndex(scores, s => s >= threshold);
            while (i + 1 < scores.Length && scores[i + 1] > scores[i]) i++;
            return (float)SampleRate / lags[i];
        }
    }

    public static EngineAudio Steady(float rpm, float load)
    {
        var synth = new EngineSynth(SampleRate);
        for (var i = 0; i < SampleRate; i++) synth.Next(rpm, load);
        return new([.. Enumerable.Range(0, SampleRate).Select(_ => synth.Next(rpm, load))]);
    }

    /// <summary>What the player would hear during a recorded drive.</summary>
    public static EngineAudio Of(IReadOnlyList<Sample> drive)
    {
        var synth = new EngineSynth(SampleRate);
        var duration = drive[^1].Time - drive[0].Time;
        var perFrame = (int)(SampleRate * duration / (drive.Count - 1));
        return new([.. drive.SelectMany(s => Enumerable.Range(0, perFrame).Select(_ => synth.Next(s.EngineRpm, s.EngineLoad)))]);
    }

    public EngineAudio Slice(float from, float to) => new(samples[(int)(from * SampleRate)..(int)(to * SampleRate)]);

    private float Similarity(int lag)
    {
        float product = 0, energy = 1e-9f;
        for (var i = 0; i + lag < samples.Length; i++)
        {
            product += samples[i] * samples[i + lag];
            energy += samples[i] * samples[i];
        }
        return product / energy;
    }
}
