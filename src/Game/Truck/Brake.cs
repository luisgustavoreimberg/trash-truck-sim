using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Brake of one wheel. It heats with the energy it takes out of the wheel, so the engine brake does not warm it
/// up, and a stopped or locked wheel hardly does.
/// </summary>
public sealed class Brake
{
    private const float AmbientC = 20;

    public float TemperatureC { get; private set; } = AmbientC;

    /// <summary>Fraction of the cold force it still has, down from 1 as it overheats.</summary>
    public float Strength(TruckSpec spec) => Mathf.Lerp(
        1, spec.FadedBrakeFraction,
        Mathf.Clamp(Mathf.InverseLerp(spec.BrakeFadeStartC, spec.BrakeFadeEndC, TemperatureC), 0, 1));

    /// <param name="joules">Energy taken from the wheel.</param>
    public void Absorb(TruckSpec spec, float joules) => TemperatureC += joules / spec.BrakeHeatCapacity;

    public void Cool(TruckSpec spec, float delta) =>
        TemperatureC = Mathf.Lerp(AmbientC, TemperatureC, Mathf.Exp(-delta / spec.BrakeCoolingTime));
}
