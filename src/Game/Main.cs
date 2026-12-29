using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        var shift = new Shift(new Route([new CollectionStop(wasteKg: 40)]));
        GD.Print($"Turno iniciado. Paradas pendentes: {shift.PendingStops.Count}");
    }
}
