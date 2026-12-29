# 14: Mecanismo de coleta

**What to build:** O jogador inicia o jogo com um turno em andamento, alinha o caminhão à lixeira, opera o braço e compacta. O caminhão fica mais pesado.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md), [13: Regras do turno (núcleo)](13-regras-do-turno.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T14 · 8 pontos · Subagent Opus 5.6, com revisão

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] O jogo indica se a posição é válida
- [ ] O braço só funciona com o caminhão parado e alinhado
- [ ] A lixeira é erguida, esvaziada e devolvida de forma visível
- [ ] O caminhão não sai com o braço em movimento
- [ ] O jogador aciona o compactador para concluir o ciclo
- [ ] O peso aumenta quando a lixeira é esvaziada, com o valor vindo do núcleo
- [ ] O jogo avisa quando a próxima lixeira não cabe
- [ ] Testes cobrem caminhão mal posicionado e coleta completa
- [ ] A mudança passou por revisão
