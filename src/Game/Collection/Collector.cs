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
    OpeningTailgate,
    Unloading,
    ClosingTailgate,
}

/// <summary>
/// Collects the bins of a shift with the arm and the compactor of a truck, and unloads it at the plant, on the driver's commands.
/// It outlives the truck: another one may take its place at any moment.
/// </summary>
public sealed class Collector(Shift shift, IReadOnlyList<Bin> bins, Transform3D unloadingBay)
{
    /// <summary>Close enough for the driver to be heading for the bin, or for the unloading bay, in m.</summary>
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

    /// <summary>The bin of the next stop of the route, or null with none pending.</summary>
    public Bin? NextBin => shift.NextStop is { } next ? bins.First(bin => bin.Stop == next) : null;

    public int PendingCount => shift.PendingStops.Count;

    public int StopCount => bins.Count;

    /// <summary>In the order of the route.</summary>
    public IEnumerable<string> StopNames => bins.Select(bin => bin.DisplayName);

    /// <summary>Whether the truck is close to the unloading bay of the plant.</summary>
    public bool IsNearBay { get; private set; }

    public BayPlacement BayPlacement { get; private set; }

    /// <summary>What to correct to be able to unload. Means nothing away from the bay.</summary>
    public IReadOnlyList<BayProblem> BayProblems { get; private set; } = [];

    /// <summary>What the shift has on board, whatever the test load.</summary>
    public double CollectedKg => shift.PayloadKg;

    /// <summary>Whether the shift has something to leave at the plant, wherever the truck is.</summary>
    public bool HasLoadToDeliver => shift.HasLoadToDeliver;

    /// <summary>What the last unloading left at the plant, until the truck goes away from the bay or collects again. Null before one.</summary>
    public double? LastDeliveryKg { get; private set; }

    /// <summary>Everything the shift has left at the plant.</summary>
    public double DeliveredKg => shift.DeliveredKg;

    /// <summary>To feel how the truck drives with another weight. While set, it takes the place of the shift's load, and the shift knows nothing of it.</summary>
    public float? TestLoadKg { get; set; }

    /// <summary>What the truck is to carry now.</summary>
    public float PayloadKg => TestLoadKg ?? (float)shift.PayloadKg;

    /// <summary>
    /// Goes on with a truck that is already in the scene. The shift continues with what it had on board. A bin in the air goes back to
    /// its place, still full if it had not been emptied; if it had, the new truck has its waste to compact.
    /// An unloading cut short counts from the moment the waste begins to fall: before it, the load is still on board.
    /// </summary>
    public void Use(Truck truck)
    {
        _lifted?.PutBack();
        _lifted = null;
        if (_truck is not null) _truck.Collided -= shift.RecordCollision;
        _truck = truck;
        _truck.Collided += shift.RecordCollision;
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
                if (compactorPressed && IsNearBay && BayProblems.Count == 0 && HasLoadToDeliver)
                {
                    Enter(CollectionPhase.OpeningTailgate);
                    break;
                }

                if (!armPressed || NearbyBin is null || PlacementProblems.Count > 0 || NearbyRefusal is not null) break;
                _lifted = NearbyBin;
                Enter(CollectionPhase.Raising);
                break;

            case CollectionPhase.OpeningTailgate:
                _truck.Tailgate.Open(Progress(spec.TailgateTime));
                if (_phaseTime < spec.TailgateTime) break;
                var load = shift.PayloadKg;
                if (shift.Unload())
                {
                    LastDeliveryKg = load;
                    Enter(CollectionPhase.Unloading);
                }
                else
                {
                    // The shift ended meanwhile.
                    Enter(CollectionPhase.ClosingTailgate);
                }

                break;

            case CollectionPhase.Unloading:
                _truck.Tailgate.Drop(Progress(spec.UnloadingTime));
                if (_phaseTime >= spec.UnloadingTime) Enter(CollectionPhase.ClosingTailgate);
                break;

            case CollectionPhase.ClosingTailgate:
                _truck.Tailgate.Open(1 - Progress(spec.TailgateTime));
                if (_phaseTime >= spec.TailgateTime) Enter(CollectionPhase.Idle);
                break;

            case CollectionPhase.Raising:
                MoveArm(Progress(spec.ArmLiftTime));
                if (_phaseTime < spec.ArmLiftTime) break;
                _hasLooseWaste = shift.Collect(_lifted!.Stop) is null;
                LastDeliveryKg = null;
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
        _truck.IsHeld = phase is not (CollectionPhase.Idle or CollectionPhase.AwaitingCompaction or CollectionPhase.Compacting);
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

        IsNearBay = _truck.GlobalPosition.DistanceTo(unloadingBay.Origin) < NearbyDistance;
        BayPlacement = BayPlacement.Of(_truck, unloadingBay);
        BayProblems = BayPlacement.ProblemsFor(_truck.Spec);
        if (!IsNearBay) LastDeliveryKg = null;
    }
}
