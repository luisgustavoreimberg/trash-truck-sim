# 16: Dinheiro e XP

**What to build:** Ao encerrar um turno, o resultado traz pagamento, dedução, energia e XP corretos, e batidas eliminam o bônus.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md), [13: Regras do turno (núcleo)](13-regras-do-turno.md)

**Status:** resolved

**Tarefa no roadmap:** T16 · 5 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] Serviço de R$ 1.000 com 4 de 10 paradas pendentes paga R$ 600
- [x] Só a carga entregue paga energia, por peso e tipo
- [x] O XP do serviço é proporcional às paradas concluídas
- [x] O bônus exige todas as paradas e nenhuma colisão relevante
- [x] Turno sem paradas concluídas não paga serviço nem XP
- [x] Bater em um muro conta como colisão; passar por irregularidades da via, não
- [x] Dinheiro e XP acumulam entre turnos enquanto o jogo está aberto
- [x] As regras são testadas pelo resumo do turno

## Comments

### Como ficou (30/12/2026)

- **Resumo:** `Shift.Summary` existe só depois de `End()` e traz pagamento, dedução, energia, XP do serviço e bônus.
- **Valores provisórios, a calibrar na T19:** serviço de R$ 1.000, 100 XP e bônus de 50 XP, em `Main.cs`; energia residencial a R$ 0,20 por kg, em `WasteType.cs`.
- **Arredondamento:** dinheiro em centavos. A dedução é o valor menos o pagamento, para a soma fechar.
- **Rota:** recusa a mesma parada duas vezes. Uma rota vazia não paga nada.
- **O que é colisão:** vale a velocidade de aproximação na direção da superfície tocada, um tick antes do contato. Ela não depende da carga. O limite é 1,0 m/s, em `SmallTruck.tres`.
- **Medidas:** muro em velocidade moderada, 3,9 m/s; bloqueio da avenida, 8,4 m/s; encostada no muro, 0,4 m/s; raspada de lado a 7,9 m/s, 0,4 m/s. As voltas no vilarejo, a rampa, as ondulações e as quedas de 1 m não têm contato. Nada foi medido entre 0,4 e 3,9 m/s.
- **Fundo do caminhão:** raspar não conta. Tombar de lado conta.
- **Sem cenário próprio:** colisão causada só pelo giro do caminhão, como a traseira batendo ao manobrar.
- **Painel:** a linha "Condução limpa" mostra se já houve colisão no turno.
- **Para a T18:** nada no jogo encerra o turno ainda. `Earnings` acumula dinheiro e XP no núcleo, com teste, e falta criar um no jogo e creditar cada turno encerrado.
