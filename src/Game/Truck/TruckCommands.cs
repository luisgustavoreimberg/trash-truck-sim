namespace TrashTruck.Game;

/// <summary>What a driver, human or test, asks of the truck.</summary>
/// <param name="Throttle">0 to 1.</param>
/// <param name="Brake">0 to 1.</param>
/// <param name="Steering">-1 (full left) to 1 (full right).</param>
public readonly record struct TruckCommands(float Throttle = 0, float Brake = 0, float Steering = 0);
