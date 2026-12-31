namespace TrashTruck.Core;

/// <summary>What the service is worth with every stop completed, and the bonus for doing it without a collision.</summary>
public sealed record ServiceTerms(decimal Value, int Xp, int CleanDrivingXp);
