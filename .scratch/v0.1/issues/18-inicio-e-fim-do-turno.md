# 18: Início e fim do turno

**What to build:** O jogador inicia um turno, encerra quando quiser, vê o resumo e começa outro.

**Blocked by:** [14: Mecanismo de coleta](14-mecanismo-de-coleta.md), [15: Descarga na usina](15-descarga-na-usina.md), [16: Dinheiro e XP](16-dinheiro-e-xp.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T18 · 3 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] O jogador inicia o turno pela interface, com a rota definida
- [ ] Pode encerrar de qualquer lugar
- [ ] Antes de encerrar, é avisado das paradas pendentes e da carga não entregue, e pode cancelar
- [ ] O resumo mostra pagamento, dedução, energia, XP e bônus
- [ ] Encerrar o turno credita os ganhos em um único `Earnings`, que acumula dinheiro e XP enquanto o jogo está aberto
- [ ] Um novo turno começa com o caminhão vazio na posição inicial, mesmo se ele tombou
- [ ] Tudo funciona com teclado e com controle
