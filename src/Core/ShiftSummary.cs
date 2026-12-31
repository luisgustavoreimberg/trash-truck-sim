namespace TrashTruck.Core;

/// <summary>What an ended shift earned. The deduction is what the pending stops took from the service.</summary>
public sealed record ShiftSummary(decimal ServicePay, decimal Deduction, decimal EnergyPay, int ServiceXp, int CleanDrivingXp)
{
    public decimal Money => ServicePay + EnergyPay;
    public int Xp => ServiceXp + CleanDrivingXp;
}
