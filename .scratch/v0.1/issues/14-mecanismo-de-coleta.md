# 14: Mecanismo de coleta

**What to build:** O jogador inicia o jogo com um turno em andamento, alinha o caminhão à lixeira, opera o braço e compacta. O caminhão fica mais pesado.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md), [13: Regras do turno (núcleo)](13-regras-do-turno.md)

**Status:** resolved

**Tarefa no roadmap:** T14 · 8 pontos · Subagent Opus 5.6, com revisão

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] O jogo indica se a posição é válida
- [x] O braço só funciona com o caminhão parado e alinhado
- [x] A lixeira é erguida, esvaziada e devolvida de forma visível
- [x] O caminhão não sai com o braço em movimento
- [x] O jogador aciona o compactador para concluir o ciclo
- [x] O peso aumenta quando a lixeira é esvaziada, com o valor vindo do núcleo
- [x] O jogo avisa quando a próxima lixeira não cabe
- [x] Testes cobrem caminhão mal posicionado e coleta completa
- [x] A mudança passou por revisão

## Comments

### Como ficou (30/12/2026)

- **Braço:** lateral, à direita, aprovado pelo usuário. Os resíduos caem em uma abertura atrás da cabine.
- **Ciclo:** erguer (5 s), esvaziar (2 s), devolver (5 s) e compactar (4 s). O caminhão só fica preso enquanto o braço se move. Braço em `F` ou A; compactador em `G` ou direcional para cima.
- **Tolerâncias:** lixeira de 1,6 a 2,8 m do centro do caminhão, até 0,5 m à frente ou atrás do braço, até 10° e com o caminhão parado. Ficam em `SmallTruck.tres`, com os tempos.
- **Rota:** sete paradas em `Village/Bins`, na ordem da cena, com 2.750 kg para 2.500 kg de capacidade. Na ordem, a sétima não cabe.
- **Peso:** só o `Collector` o define, a partir do turno. A tecla `C` alterna entre cheio, vazio e a carga do turno, sem alterar o turno.
- **Troca de caminhão (teclas 1 a 8):** o turno continua com a carga. A lixeira que estava no ar volta ao lugar.
- **Para a T15:** a sétima parada (`AvenueSouth`) vem antes da usina no sentido da volta. Depois de descarregar, o jogador precisa voltar ou dar outra volta.
- **Para a T18:** `Main` cria o turno ao abrir o jogo. Um turno novo exige outro `Shift` e outro `Collector`.
