using System;
using System.Globalization;
using System.Linq;
using Godot;
using TrashTruck.Core;

namespace TrashTruck.Game;

/// <summary>Covers the game before a shift, to confirm its end and to show what it earned. Works with the keyboard, the mouse and the controller.</summary>
public partial class ShiftMenu : Control
{
    private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");

    private Label _title = null!;
    private Label _body = null!;
    private Button _first = null!;
    private Button _second = null!;

    private Func<string> _describe = () => "";
    private Action? _onFirst;
    private Action? _onSecond;
    private Action? _onCancel;

    public bool IsOpen => Visible;

    public string Text => $"{_title.Text}\n{_body.Text}";

    public override void _Ready()
    {
        (_title, _body) = (GetNode<Label>("Center/Panel/Lines/Title"), GetNode<Label>("Center/Panel/Lines/Body"));
        (_first, _second) = (GetNode<Button>("Center/Panel/Lines/Buttons/First"), GetNode<Button>("Center/Panel/Lines/Buttons/Second"));
        _first.Pressed += () => _onFirst?.Invoke();
        _second.Pressed += () => _onSecond?.Invoke();
        Hide();
    }

    public override void _Process(double delta)
    {
        // The truck finishes what it was doing behind the menu, so what it says may change.
        if (IsOpen) _body.Text = _describe();
    }

    // Before the game gets it, so the key that opens the confirmation also closes it.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen || _onCancel is null || !(@event.IsActionPressed("ui_cancel") || @event.IsActionPressed("end_shift"))) return;
        GetViewport().SetInputAsHandled();
        _onCancel();
    }

    public void ShowStart(Collector collector, ServiceTerms terms, Action start)
    {
        var stops = string.Join("\n", collector.StopNames.Select((name, i) => $"{i + 1}. {name}"));
        Open("Novo turno", () => $"Rota, com {collector.StopCount} paradas:\n{stops}\n\n"
            + $"Serviço completo: {Money(terms.Value)} e {terms.Xp} XP\n"
            + $"Bônus de condução limpa: {terms.CleanDrivingXp} XP\n\n"
            + "Para encerrar o turno: Esc no teclado ou Start no controle", ("Iniciar turno", start));
    }

    public void ShowEnding(Collector collector, Action end, Action cancel) =>
        Open("Encerrar o turno?", () => DescribeEnding(collector), ("Continuar dirigindo", cancel), ("Encerrar turno", end), cancel);

    public void ShowSummary(Shift shift, Earnings earnings, Action startAnother)
    {
        var summary = shift.Summary!;
        var bonus = (shift.HasCollided, shift.PendingStops.Count > 0) switch
        {
            (true, true) => "perdido, houve colisão e paradas pendentes",
            (true, false) => "perdido, houve colisão",
            (false, true) => "perdido, houve paradas pendentes",
            _ => $"{summary.CleanDrivingXp} XP",
        };
        Open("Resumo do turno", () => $"Pagamento do serviço: {Money(summary.ServicePay)}\n"
            + $"Dedução por paradas pendentes, já descontada: {Money(summary.Deduction)}\n"
            + $"Energia: {Money(summary.EnergyPay)} por {shift.DeliveredKg:0} kg entregues\n"
            + $"Total do turno: {Money(summary.Money)}\n\n"
            + $"XP do serviço: {summary.ServiceXp} XP\n"
            + $"Bônus de condução limpa: {bonus}\n\n"
            + $"Ganhos acumulados: {Money(earnings.Money)} e {earnings.Xp} XP", ("Começar outro turno", startAnother));
    }

    private static string DescribeEnding(Collector collector)
    {
        var pending = collector.PendingCount == 0 ? "Todas as paradas concluídas."
            : $"Paradas pendentes: {collector.PendingCount} de {collector.StopCount}. Elas reduzem o pagamento e eliminam o bônus.";
        var load = collector.CollectedKg == 0 ? "Nenhuma carga a entregar."
            : $"Carga não entregue: {collector.CollectedKg:0} kg. Ela não será paga.";
        return $"{pending}\n{load}";
    }

    private static string Money(decimal value) => $"R$ {value.ToString("N2", Brazilian)}";

    private void Open(string title, Func<string> describe, (string Label, Action Action) first, (string Label, Action Action)? second = null, Action? cancel = null)
    {
        _title.Text = title;
        _describe = describe;
        _body.Text = describe();
        (_first.Text, _onFirst) = first;
        _second.Visible = second is not null;
        (_second.Text, _onSecond) = second ?? ("", () => { });
        _onCancel = cancel;
        Show();
        // The controller and the arrow keys only move from a button that has the focus.
        _first.GrabFocus();
    }
}
