# 15: Descarga na usina

**What to build:** O jogador descarrega na usina no meio do turno e volta para as paradas pendentes com o caminhão leve.

**Blocked by:** [14: Mecanismo de coleta](14-mecanismo-de-coleta.md)

**Status:** resolved

**Tarefa no roadmap:** T15 · 3 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] A descarga só funciona com o caminhão posicionado na área da usina
- [x] O compactador esvazia e o caminhão volta ao peso vazio
- [x] O jogo mostra o peso entregue
- [x] O turno continua com as paradas pendentes
- [x] Um teste cobre coleta, descarga e retomada

## Comments

### Como ficou (30/12/2026)

- **Vaga:** retângulo amarelo em frente ao portão da usina, com uma grelha no fundo. O caminhão entra de ré. A posição é o nó `PowerPlant/UnloadingBay`.
- **Ciclo:** a tampa traseira abre (2 s), a carga cai (4 s) e a tampa fecha (2 s). O caminhão fica preso enquanto isso. O comando é o do compactador: `G` ou direcional para cima.
- **Tolerâncias:** 1 m para os lados, 1 m no comprimento, 10° e parado. Ficam em `SmallTruck.tres`, com os tempos.
- **Peso:** o núcleo registra a entrega quando a tampa termina de abrir. Trocar de caminhão antes disso mantém a carga; depois, ela já conta como entregue.
- **Resíduo por compactar:** é preciso compactar antes de descarregar.
- **Aviso:** mostra o peso entregue e o total do turno até o caminhão se afastar 15 m da vaga ou coletar de novo.
- **Para a T16:** o peso entregue está em `Shift.DeliveredKg`.
- **Para a T18:** com o turno encerrado, a descarga é recusada e o aviso diz "O turno terminou".
