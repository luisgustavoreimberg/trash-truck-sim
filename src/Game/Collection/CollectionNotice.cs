using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Tells the player, in few words, how the collection is going and what to do next.</summary>
public partial class CollectionNotice : Label
{
    public void Show(Collector collector) => Text = Describe(collector) + collector.TestLoadKg switch
    {
        null => "",
        0 => "\nCARGA DE TESTE: caminhão vazio, sem alterar o turno. C volta à carga do turno",
        _ => "\nCARGA DE TESTE: caminhão cheio, sem alterar o turno. C esvazia",
    };

    public static string Describe(Collector collector)
    {
        var now = collector.Phase switch
        {
            CollectionPhase.Raising => "Erguendo a lixeira",
            CollectionPhase.Emptying => "Esvaziando a lixeira",
            CollectionPhase.Lowering => "Devolvendo a lixeira",
            CollectionPhase.AwaitingCompaction => "Acione o compactador: G, ou direcional para cima",
            CollectionPhase.Compacting => "Compactando",
            _ => DescribeNearbyBin(collector),
        };
        var warning = collector.NextStopThatDoesNotFit is { } stop
            ? $"A próxima lixeira não cabe no compactador ({stop.WasteKg:0} kg): descarregue na usina antes" : "";
        return string.Join("\n", new[] { now, warning }.Where(line => line != ""));
    }

    private static string DescribeNearbyBin(Collector collector)
    {
        if (collector.NearbyBin is null) return "";
        switch (collector.NearbyRefusal)
        {
            case Core.CollectionRefusal.ShiftEnded: return "O turno terminou";
            case Core.CollectionRefusal.DoesNotFit: return "Esta lixeira não cabe no compactador";
        }

        if (collector.PlacementProblems.Count == 0) return "Posição válida. Acione o braço: F, ou botão A";
        return "Lixeira próxima: " + string.Join(", ", collector.PlacementProblems.Select(problem => Describe(problem, collector.Placement)));
    }

    private static string Describe(PlacementProblem problem, Placement placement) => problem switch
    {
        PlacementProblem.OnLeftSide => "fica à esquerda, e o braço é do lado direito",
        PlacementProblem.TooFarBehind => $"avance {placement.Ahead:0.0} m",
        PlacementProblem.TooFarAhead => $"recue {-placement.Ahead:0.0} m",
        PlacementProblem.TooClose => "afaste o caminhão para a esquerda",
        PlacementProblem.TooFar => "chegue mais à direita",
        PlacementProblem.Crooked => $"endireite {placement.AngleDegrees:0}°",
        _ => "pare o caminhão",
    };
}
