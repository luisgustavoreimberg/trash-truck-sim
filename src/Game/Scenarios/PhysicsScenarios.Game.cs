using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>Plays the whole game, from its own scene, through keys and controller buttons: one shift with each.</summary>
public partial class PhysicsScenarios
{
    /// <summary>After the other scenarios that press keys, as those reach this game too.</summary>
    private const float GameFrom = 70;

    /// <summary>In a world of its own, away from the trucks of the other scenarios.</summary>
    private SubViewport _game = null!;
    private Main _main = null!;
    private ShiftMenu _menu = null!;
    private float _gameTime;
    private float _nextStepAt = GameFrom;
    private IEnumerator<float> _play = null!;
    private bool _hasPlayed;

    private void AddGame()
    {
        _game = new SubViewport { OwnWorld3D = true };
        _main = GD.Load<PackedScene>("res://Main.tscn").Instantiate<Main>();
        _game.AddChild(_main);
        AddChild(_game);
        _menu = _main.GetNode<ShiftMenu>("ShiftMenu");
        _play = Play().GetEnumerator();
    }

    private void PlayGame(float delta)
    {
        _gameTime += delta;
        while (!_hasPlayed && _gameTime >= _nextStepAt)
        {
            if (_play.MoveNext()) _nextStepAt += _play.Current;
            else _hasPlayed = true;
        }
    }

    private void CheckGame() => Affirm("todos os passos foram jogados", _hasPlayed);

    private void Affirm(string what, bool isTrue) => Check($"Jogo: {what}", isTrue ? 1 : 0, ok => ok == 1, "sim");

    private void Affirm(string what, string shown, params string[] parts) =>
        Affirm($"{what} ({shown.Replace("\n", " | ")})", parts.All(shown.Contains));

    /// <summary>To the menu, and to the controls that read the pressed buttons.</summary>
    private void Press(InputEvent @event)
    {
        Send(@event);
        _game.PushInput(@event);
    }

    /// <summary>Each step yields how long to wait for the next one, in s.</summary>
    private IEnumerable<float> Play() => PlayByKeyboard().Concat(PlayByController());

    private IEnumerable<float> PlayByKeyboard()
    {
        Affirm("abre com a rota", _menu.Text, ["Novo turno", "7 paradas", .. VillageBins.Select(bin => bin.DisplayName)]);
        var start = _main.Truck.GlobalPosition;
        Press(KeyEvent(Key.W, true));
        yield return 2;
        Press(KeyEvent(Key.W, false));
        Affirm("antes de iniciar, o acelerador não move o caminhão", _menu.IsOpen && _main.Truck.GlobalPosition.DistanceTo(start) < 0.2f);

        foreach (var wait in Tap(Key.Enter)) yield return wait;
        Affirm("Enter inicia o turno", !_menu.IsOpen);
        Press(KeyEvent(Key.W, true));
        yield return 3;
        Affirm("depois de iniciar, o caminhão anda", _main.Truck.ForwardSpeed > 2);

        var shift = _main.Shift;
        foreach (var wait in Tap(Key.Escape)) yield return wait;
        Affirm("em movimento, avisa do que falta", _menu.Text, "Encerrar o turno?", "Paradas pendentes: 7 de 7", "Nenhuma carga");
        yield return 3;
        Affirm("com o menu aberto, o caminhão freia", Mathf.Abs(_main.Truck.ForwardSpeed) < 0.1f);
        Press(KeyEvent(Key.W, false));
        foreach (var wait in Tap(Key.Escape)) yield return wait;
        Affirm("Esc cancela e o turno continua", !_menu.IsOpen && _main.Shift == shift && !shift.IsEnded);

        Press(KeyEvent(Key.S, true));
        foreach (var wait in Collect(0, KeyEvent(Key.F, true), KeyEvent(Key.F, false), KeyEvent(Key.G, true), KeyEvent(Key.G, false))) yield return wait;

        // The worst that can be left behind: the test load on, a bin in the air and the truck on its side.
        foreach (var wait in Tap(Key.C)) yield return wait;
        Affirm("C põe a carga de teste", _main.Truck.PayloadKg == CollectingTruck.PayloadCapacityKg);
        MoveTruckTo(PulledOverBy(VillageBins[1]));
        yield return 1.5f;
        foreach (var wait in Tap(Key.F)) yield return wait;
        yield return CollectingTruck.ArmLiftTime * 0.62f;
        var lifted = GameBins[1];
        Affirm("lixeira no ar", lifted.GlobalPosition.DistanceTo(lifted.Place.Origin) > 0.3f);
        foreach (var wait in Tap(Key.Escape)) yield return wait;
        Affirm("avisa da carga do turno, não da de teste", _menu.Text, "Paradas pendentes: 6 de 7", "Carga não entregue: 350 kg");
        var place = _main.Truck.GlobalTransform;
        _main.Truck.GlobalTransform = new(place.Basis * new Basis(Vector3.Back, Mathf.Pi / 2), place.Origin + Vector3.Up * 1.3f);
        yield return 0.5f;
        Affirm("tombar conta como colisão", _main.Shift.HasCollided);

        foreach (var wait in Tap(Key.Right)) yield return wait;
        foreach (var wait in Tap(Key.Enter)) yield return wait;
        Affirm("ainda há uma lixeira fora do lugar ao encerrar", lifted.GlobalPosition.DistanceTo(lifted.Place.Origin) > 0.1f);
        yield return 1;
        Affirm("o caminhão está tombado", _main.Truck.GlobalBasis.Y.Y < 0.5f);
        Affirm("resumo de um turno interrompido", _menu.Text, "Resumo do turno", "Pagamento do serviço: R$ 142,86",
            "Dedução por paradas pendentes, já descontada: R$ 857,14", "Energia: R$ 0,00", "Total do turno: R$ 142,86", "XP do serviço: 14 XP", "perdido, houve colisão e paradas pendentes",
            "Ganhos acumulados: R$ 142,86 e 14 XP");
        foreach (var wait in Tap(Key.Escape)) yield return wait;
        Affirm("Esc não fecha o resumo", _menu.Text, "Resumo do turno");

        foreach (var wait in Tap(Key.Enter)) yield return wait;
        yield return 1.5f;
        CheckNewShift("outro turno, depois de tombar", shift);
        Press(KeyEvent(Key.S, false));
    }

    private IEnumerable<float> PlayByController()
    {
        var shift = _main.Shift;
        Press(Axis(JoyAxis.TriggerRight, 1));
        yield return 3;
        Affirm("o gatilho move o caminhão", _main.Truck.ForwardSpeed > 2);
        Press(Axis(JoyAxis.TriggerRight, 0));
        Press(Axis(JoyAxis.TriggerLeft, 1));

        // Beside a bin, where the arm would work.
        MoveTruckTo(PulledOverBy(VillageBins[0]));
        yield return 1.5f;
        foreach (var wait in Tap(JoyButton.Start)) yield return wait;
        Affirm("Start pede confirmação", _menu.Text, "Encerrar o turno?");
        Press(ButtonEvent(JoyButton.B, true));
        yield return 0.5f;
        Affirm("B cancela sem engatar a ré", !_menu.IsOpen && !_main.Truck.Commands.Reverse);
        Press(ButtonEvent(JoyButton.B, false));
        yield return 0.1f;

        foreach (var wait in Tap(JoyButton.Start)) yield return wait;
        foreach (var wait in Tap(JoyButton.A)) yield return wait;
        yield return 0.3f;
        Affirm("A cancela sem acionar o braço", !_menu.IsOpen && _main.Collector.Phase == CollectionPhase.Idle && _main.Shift == shift);

        foreach (var wait in Collect(0, ButtonEvent(JoyButton.A, true), ButtonEvent(JoyButton.A, false),
            ButtonEvent(JoyButton.DpadUp, true), ButtonEvent(JoyButton.DpadUp, false))) yield return wait;
        MoveTruckTo(UnloadingBay);
        yield return 1.5f;
        foreach (var wait in Tap(JoyButton.DpadUp)) yield return wait;
        yield return CollectingTruck.TailgateTime * 0.5f;
        foreach (var wait in Tap(JoyButton.Start)) yield return wait;
        Affirm("durante a descarga, ainda avisa da carga", _menu.Text, "Carga não entregue: 350 kg");
        yield return UnloadingWorkTime;
        Affirm("o aviso acompanha a descarga", _menu.Text, "Paradas pendentes: 6 de 7", "Nenhuma carga");
        Affirm("sem colisão até aqui", !shift.HasCollided);

        foreach (var wait in Tap(JoyButton.DpadRight)) yield return wait;
        foreach (var wait in Tap(JoyButton.A)) yield return wait;
        Affirm("dois turnos somam", _menu.Text, "Energia: R$ 70,00 por 350 kg", "Total do turno: R$ 212,86", "perdido, houve paradas pendentes",
            "Ganhos acumulados: R$ 355,72 e 28 XP");
        foreach (var wait in Tap(JoyButton.A)) yield return wait;
        yield return 1.5f;
        CheckNewShift("outro turno, pelo controle", shift);

        // The old truck is then where the new one goes.
        shift = _main.Shift;
        foreach (var button in new[] { JoyButton.Start, JoyButton.DpadRight, JoyButton.A })
            foreach (var wait in Tap(button)) yield return wait;
        Affirm("turno sem nenhuma parada", _menu.Text, "Total do turno: R$ 0,00", "XP do serviço: 0 XP", "Ganhos acumulados: R$ 355,72 e 28 XP");
        foreach (var wait in Tap(JoyButton.A)) yield return wait;
        yield return 1.5f;
        CheckNewShift("outro turno, com o caminhão anterior no ponto de partida", shift);

        // Collecting is not what is on trial here.
        foreach (var stop in _main.Shift.PendingStops)
        {
            _main.Shift.Collect(stop);
            _main.Shift.Unload();
        }

        foreach (var wait in Tap(JoyButton.Start)) yield return wait;
        Affirm("sem nada a perder, o aviso diz isso", _menu.Text, "Todas as paradas concluídas", "Nenhuma carga");
        foreach (var button in new[] { JoyButton.DpadRight, JoyButton.A })
            foreach (var wait in Tap(button)) yield return wait;
        Affirm("turno completo e limpo", _menu.Text, "Pagamento do serviço: R$ 1.000,00", "Energia: R$ 550,00 por 2750 kg",
            "Bônus de condução limpa: 50 XP", "Ganhos acumulados: R$ 1.905,72 e 178 XP");
        Press(Axis(JoyAxis.TriggerLeft, 0));
    }

    private Bin[] GameBins => [.. _main.GetNode("Village/Bins").GetChildren().Cast<Bin>()];

    /// <summary>With the brake already held.</summary>
    private IEnumerable<float> Collect(int stop, InputEvent arm, InputEvent armUp, InputEvent compactor, InputEvent compactorUp)
    {
        MoveTruckTo(PulledOverBy(VillageBins[stop]));
        yield return 1.5f;
        foreach (var wait in Tap(arm, armUp)) yield return wait;
        yield return ArmWorkTime + 0.3f;
        foreach (var wait in Tap(compactor, compactorUp)) yield return wait;
        yield return CollectingTruck.CompactionTime + 0.3f;
        Affirm($"coleta da parada {stop + 1}", _main.Shift.PayloadKg == VillageBins[stop].WasteKg && _main.Collector.Phase == CollectionPhase.Idle);
    }

    /// <summary>To a place given in the village of the other scenarios.</summary>
    private void MoveTruckTo(Transform3D place)
    {
        var truck = _main.Truck;
        truck.GlobalTransform = _main.GetNode<Node3D>("Village").GlobalTransform * Village.GlobalTransform.AffineInverse() * place;
        truck.LinearVelocity = truck.AngularVelocity = Vector3.Zero;
    }

    private void CheckNewShift(string what, Core.Shift last)
    {
        var (truck, shift) = (_main.Truck, _main.Shift);
        var start = _main.GetNode<Marker3D>("Village/Spots/Start").GlobalPosition;
        Affirm($"{what}: começa sem voltar ao menu", !_menu.IsOpen && shift != last && !shift.IsEnded);
        Check($"Jogo: {what}: distância do ponto de partida", truck.GlobalPosition.DistanceTo(start), d => d < 0.5f, "m");
        Affirm($"{what}: em pé", truck.GlobalBasis.Y.Y > 0.99f);
        Affirm($"{what}: vazio", truck.PayloadKg == 0 && truck.Mass == truck.Spec.MassKg && shift.PayloadKg == 0);
        Affirm($"{what}: todas as paradas pendentes", shift.PendingStops.Count == VillageBins.Length);
        Affirm($"{what}: lixeiras no lugar", GameBins.All(bin => bin.GlobalTransform.IsEqualApprox(bin.Place)));
        Affirm($"{what}: sem colisão", !shift.HasCollided);
    }

    private IEnumerable<float> Tap(Key key) => Tap(KeyEvent(key, true), KeyEvent(key, false));

    private IEnumerable<float> Tap(JoyButton button) => Tap(ButtonEvent(button, true), ButtonEvent(button, false));

    private IEnumerable<float> Tap(InputEvent down, InputEvent up)
    {
        Press(down);
        yield return 0.1f;
        Press(up);
        yield return 0.1f;
    }
}
