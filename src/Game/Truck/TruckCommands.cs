namespace TrashTruck.Game;

/// <summary>What a driver, human or test, asks of the truck.</summary>
/// <param name="Throttle">0 to 1.</param>
/// <param name="Brake">0 to 1.</param>
/// <param name="Steering">-1 (full left) to 1 (full right).</param>
/// <param name="Reverse">Engages reverse as soon as the truck is slow enough.</param>
/// <param name="ManualGear">Forward gear held by the driver, from 1. Null lets the gearbox choose.</param>
public readonly record struct TruckCommands(
    float Throttle = 0, float Brake = 0, float Steering = 0, bool Reverse = false, int? ManualGear = null);
