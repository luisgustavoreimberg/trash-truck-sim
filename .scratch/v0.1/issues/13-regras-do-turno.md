# 13: Regras do turno (núcleo)

**What to build:** O núcleo executa um turno completo por testes: iniciar com uma rota, coletar, descarregar e encerrar.

**Blocked by:** [01: Preparar o projeto](01-preparar-projeto.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T13 · 5 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] Desenvolvido por TDD, pela interface pública do turno
- [ ] As paradas podem ser coletadas em qualquer ordem, uma única vez cada
- [ ] A próxima parada é a primeira pendente da rota
- [ ] Uma lixeira que não cabe inteira no compactador é recusada, com o motivo
- [ ] Um turno aceita várias descargas e soma o peso entregue
- [ ] O turno pode ser encerrado a qualquer momento, com ou sem pendências e carga
- [ ] Ações depois do encerramento são recusadas
- [ ] O núcleo continua sem depender do Godot
