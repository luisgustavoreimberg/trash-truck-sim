using System.Collections.Generic;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

public enum CollectionPhase
{
    /// <summary>Ready for a bin.</summary>
    Idle,
    Raising,
    Emptying,
    Lowering,
    /// <summary>The waste is in the hopper, and the arm does not work until the driver has it compacted.</summary>
    AwaitingCompaction,
    Compacting,
}

/// <summary>
/// Collects the bins of a shift with the arm and the compactor of a truck, on the driver's commands.
/// It outlives the truck: another one may take its place at any moment.
/// </summary>
public sealed class Collector(Shift shift, IReadOnlyList<Bin> bins)
{
    /// <summary>Close enough for the driver to be heading for the bin, in m.</summary>
    private const float NearbyDistance = 15;

    private Truck _truck = null!;
    private Bin? _lifted;
    private bool _hasLooseWaste;
    private float _phaseTime;
    private bool _armWasPressed;
    private bool _compactorWasPressed;

    public CollectionPhase Phase { get; private set; }

    /// <summary>The closest bin still to be collected, or null with none nearby.</summary>
    public Bin? NearbyBin { get; private set; }

    /// <summary>Where the nearby bin is. Means nothing without one.</summary>
    public Placement Placement { get; private set; }

    /// <summary>What to correct to reach the nearby bin. Empty with the truck in a valid position, and also with no bin nearby.</summary>
    public IReadOnlyList<PlacementProblem> PlacementProblems { get; private set; } = [];

    /// <summary>Why the shift does not take the nearby bin, however well placed the truck is.</summary>
    public CollectionRefusal? NearbyRefusal => NearbyBin is null ? null : shift.RefusalFor(NearbyBin.Stop);

    /// <summary>The next stop of the route when its bin does not fit, even if it is still far away.</summary>
    public CollectionStop? NextStopThatDoesNotFit =>
        shift.NextStop is { } next && shift.RefusalFor(next) == CollectionRefusal.DoesNotFit ? next : null;

    /// <summary>To feel how the truck drives with another weight. While set, it takes the place of the shift's load, and the shift knows nothing of it.</summary>
    public float? TestLoadKg { get; set; }

    /// <summary>What the truck is to carry now.</summary>
    public float PayloadKg => TestLoadKg ?? (float)shift.PayloadKg;

    /// <summary>
    /// Goes on with a truck that is already in the scene. The shift continues with what it had on board. A bin in the air goes back to
    /// its place, still full if it had not been emptied; if it had, the new truck has its waste to compact.
    /// </summary>
    public void Use(Truck truck)
    {
        _lifted?.PutBack();
        _lifted = null;
        _truck = truck;
        _truck.PayloadKg = PayloadKg;
        // A button still held from before is not a new press.
        _armWasPressed = _compactorWasPressed = true;
        if (_hasLooseWaste) _truck.Compactor.Fill(1);
        Enter(_hasLooseWaste ? CollectionPhase.AwaitingCompaction : CollectionPhase.Idle);
        LookAround();
    }

    /// <summary>Call once every physics tick, after giving the truck its commands.</summary>
    public void Step(float delta)
    {
        LookAround();
        var commands = _truck.Commands;
        var armPressed = commands.Arm && !_armWasPressed;
        var compactorPressed = commands.Compactor && !_compactorWasPressed;
        (_armWasPressed, _compactorWasPressed) = (commands.Arm, commands.Compactor);

        _phaseTime += delta;
        var spec = _truck.Spec;
        switch (Phase)
        {
            case CollectionPhase.Idle:
                if (!armPressed || NearbyBin is null || PlacementProblems.Count > 0 || NearbyRefusal is not null) break;
                _lifted = NearbyBin;
                Enter(CollectionPhase.Raising);
                break;

            case CollectionPhase.Raising:
                MoveArm(Progress(spec.ArmLiftTime));
                if (_phaseTime < spec.ArmLiftTime) break;
                _hasLooseWaste = shift.Collect(_lifted!.Stop) is null;
                Enter(CollectionPhase.Emptying);
                break;

            case CollectionPhase.Emptying:
                MoveArm(1);
                if (_hasLooseWaste) _truck.Compactor.Fill(Progress(spec.BinEmptyingTime));
                if (_phaseTime >= spec.BinEmptyingTime) Enter(CollectionPhase.Lowering);
                break;

            case CollectionPhase.Lowering:
                MoveArm(1 - Progress(spec.ArmLiftTime));
                if (_phaseTime < spec.ArmLiftTime) break;
                _lifted!.PutBack();
                _lifted = null;
                Enter(_hasLooseWaste ? CollectionPhase.AwaitingCompaction : CollectionPhase.Idle);
                break;

            case CollectionPhase.AwaitingCompaction:
                if (compactorPressed) Enter(CollectionPhase.Compacting);
                break;

            case CollectionPhase.Compacting:
                _truck.Compactor.Compact(Progress(spec.CompactionTime));
                if (_phaseTime < spec.CompactionTime) break;
                _hasLooseWaste = false;
                Enter(CollectionPhase.Idle);
                break;
        }

        _truck.PayloadKg = PayloadKg;
    }

    private void Enter(CollectionPhase phase)
    {
        Phase = phase;
        _phaseTime = 0;
        _truck.Arm.IsMoving = phase is CollectionPhase.Raising or CollectionPhase.Emptying or CollectionPhase.Lowering;
    }

    private float Progress(float duration) => Mathf.Clamp(_phaseTime / duration, 0, 1);

    private void MoveArm(float progress) => _lifted!.MoveTo(_truck.Arm.Lift(_lifted.Place, progress));

    private void LookAround()
    {
        var pending = shift.PendingStops;
        var arm = _truck.Arm.GlobalPosition;
        NearbyBin = bins.Where(bin => pending.Contains(bin.Stop) && bin.Place.Origin.DistanceTo(arm) < NearbyDistance)
            .MinBy(bin => bin.Place.Origin.DistanceTo(arm));
        Placement = NearbyBin is null ? default : Placement.Of(_truck, NearbyBin);
        PlacementProblems = NearbyBin is null ? [] : Placement.ProblemsFor(_truck.Spec);
    }
}
