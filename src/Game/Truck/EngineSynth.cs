using System;

namespace TrashTruck.Game;

/// <summary>
/// Sound of a four-cylinder diesel, one sample at a time. Each firing is a pressure pulse with some combustion
/// rattle, coloured by the fixed resonances of the engine and exhaust. Speed and load glide to their targets, so
/// changing them never clicks.
/// </summary>
public sealed class EngineSynth(float sampleRate)
{
    private const int Cylinders = 4;
    private const float GlideSeconds = 0.04f;

    /// <summary>Slightly uneven cylinders, as in a real engine. Even ones sound like an organ pipe.</summary>
    private static readonly float[] CylinderStrength = [1, 0.93f, 1.04f, 0.96f];

    private readonly float _glide = 1 - MathF.Exp(-1 / (GlideSeconds * sampleRate));
    private readonly Resonator _exhaust = new(sampleRate, frequency: 95, sharpness: 1.2f);
    private readonly Resonator _block = new(sampleRate, frequency: 320, sharpness: 1.5f);
    private readonly Resonator _rattle = new(sampleRate, frequency: 1500, sharpness: 1.5f);
    private readonly Random _random = new(1);

    private float _rpm;
    private float _load;

    /// <summary>Position in the working cycle of two engine turns, counted in firings.</summary>
    private float _cycle;

    public float Next(float targetRpm, float targetLoad)
    {
        _rpm += (targetRpm - _rpm) * _glide;
        _load += (targetLoad - _load) * _glide;
        _cycle = (_cycle + _rpm / 120 * Cylinders / sampleRate) % Cylinders;

        var cylinder = (int)_cycle;
        var sinceFiring = _cycle - cylinder;
        // Rises fast but not instantly, and is back to zero by the next firing.
        var pulse = (1 - MathF.Exp(-sinceFiring * 25)) * MathF.Exp(-sinceFiring * 6) * CylinderStrength[cylinder];
        var noise = _random.NextSingle() * 2 - 1;

        var tone = 1.6f * _exhaust.Next(pulse) + (0.7f + 0.9f * _load) * _block.Next(pulse);
        var rattle = (0.25f + 0.35f * _load) * _rattle.Next(pulse * noise);
        var volume = 0.4f + 0.6f * _load;
        return MathF.Tanh((tone + rattle) * volume);
    }

    /// <summary>Band-pass filter with unit gain at its frequency.</summary>
    private sealed class Resonator
    {
        private readonly float _input, _feedback1, _feedback2;
        private float _in1, _in2, _out1, _out2;

        public Resonator(float sampleRate, float frequency, float sharpness)
        {
            var angle = MathF.Tau * frequency / sampleRate;
            var alpha = MathF.Sin(angle) / (2 * sharpness);
            _input = alpha / (1 + alpha);
            _feedback1 = 2 * MathF.Cos(angle) / (1 + alpha);
            _feedback2 = -(1 - alpha) / (1 + alpha);
        }

        public float Next(float input)
        {
            var output = _input * (input - _in2) + _feedback1 * _out1 + _feedback2 * _out2;
            (_in2, _in1) = (_in1, input);
            (_out2, _out1) = (_out1, output);
            return output;
        }
    }
}
