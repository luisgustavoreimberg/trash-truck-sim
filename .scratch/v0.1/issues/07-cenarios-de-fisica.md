# 07: Cenários automáticos de física

**What to build:** Um único comando testa a física sem abrir a janela do jogo e informa o que passou e o que falhou.

**Blocked by:** [04: Motor e transmissão](04-motor-e-transmissao.md), [05: Freios com aquecimento](05-freios-com-aquecimento.md), [06: Peso variável](06-peso-variavel.md)

**Status:** resolved

**Tarefa no roadmap:** T07 · 5 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] Os cenários usam a mesma interface de comandos do jogador
- [x] Execuções repetidas dão o mesmo veredito
- [x] Cenários: repouso, frenagem, subida e curva, comparando vazio e cheio
- [x] Cenário: frenagem no asfalto contra a terra
- [x] Cenário: descida carregado superaquece os freios em marcha alta e não em marcha reduzida
- [x] Os testes comparam comportamentos, sem fixar valores antes de T09
- [x] Uma falha devolve código de erro e mostra os valores medidos
