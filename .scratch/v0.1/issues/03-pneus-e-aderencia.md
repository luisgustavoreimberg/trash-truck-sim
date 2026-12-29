# 03: Pneus e aderência

**What to build:** O caminhão acelera, freia e faz curvas na pista com forças vindas dos pneus, e escorrega quando exigido demais. Uma força de motor provisória basta até T04.

**Blocked by:** [02: Chassi e suspensão](02-chassi-e-suspensao.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T03 · 8 pontos · Subagent Opus 5.6, com revisão

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] A força de cada pneu depende da carga sobre a roda, do escorregamento e do piso
- [ ] Tração e curva disputam a mesma aderência
- [ ] Frear na terra exige mais distância que no asfalto
- [ ] Excesso de velocidade em curva causa perda de aderência, sem comportamento explosivo
- [ ] O caminhão continua estável em baixa velocidade e parado na rampa com o freio acionado
- [ ] A mudança passou por revisão
