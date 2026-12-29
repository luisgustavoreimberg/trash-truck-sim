# 16: Dinheiro e XP

**What to build:** Ao encerrar um turno, o resultado traz pagamento, dedução, energia e XP corretos, e batidas eliminam o bônus.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md), [13: Regras do turno (núcleo)](13-regras-do-turno.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T16 · 5 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] Serviço de R$ 1.000 com 4 de 10 paradas pendentes paga R$ 600
- [ ] Só a carga entregue paga energia, por peso e tipo
- [ ] O XP do serviço é proporcional às paradas concluídas
- [ ] O bônus exige todas as paradas e nenhuma colisão relevante
- [ ] Turno sem paradas concluídas não paga serviço nem XP
- [ ] Bater em um muro conta como colisão; passar por irregularidades da via, não
- [ ] Dinheiro e XP acumulam entre turnos enquanto o jogo está aberto
- [ ] As regras são testadas pelo resumo do turno
