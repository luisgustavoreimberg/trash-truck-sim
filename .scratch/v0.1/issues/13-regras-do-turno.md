# 13: Regras do turno (núcleo)

**What to build:** O núcleo executa um turno completo por testes: iniciar com uma rota, coletar, descarregar e encerrar.

**Blocked by:** [01: Preparar o projeto](01-preparar-projeto.md)

**Status:** resolved

**Tarefa no roadmap:** T13 · 5 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] Desenvolvido por TDD, pela interface pública do turno
- [x] As paradas podem ser coletadas em qualquer ordem, uma única vez cada
- [x] A próxima parada é a primeira pendente da rota
- [x] Uma lixeira que não cabe inteira no compactador é recusada, com o motivo
- [x] Um turno aceita várias descargas e soma o peso entregue
- [x] O turno pode ser encerrado a qualquer momento, com ou sem pendências e carga
- [x] Ações depois do encerramento são recusadas
- [x] O núcleo continua sem depender do Godot

## Comments

### Como ficou (30/12/2026)

- **Recusas:** `Shift.Collect` devolve o motivo (`CollectionRefusal`) ou nada quando coletou. Uma recusa não muda o turno.
- **Para a T14:** hoje só se descobre que a lixeira não cabe ao tentar coletar. Para avisar antes de erguer o braço, expor uma consulta sem efeito e usá-la também em `Collect`.
- **Para a T16:** valor do serviço, colisões e resumo entram por acréscimo.
