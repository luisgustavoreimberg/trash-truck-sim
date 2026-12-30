# 10: Vias do vilarejo

**What to build:** O jogador percorre um vilarejo curto que reúne todos os desafios de direção, ao lado da usina.

**Blocked by:** [09: Ajuste e decisão](09-ajuste-e-decisao.md)

**Status:** resolved

**Tarefa no roadmap:** T10 · 5 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] Há uma pequena avenida, ruas estreitas, estrada de terra, subida e descida íngremes
- [x] Um trajeto curto passa por todos esses trechos
- [x] O caminhão completa o trajeto vazio e cheio
- [x] Há casas simples e uma área de descarga da usina
- [x] A área fora das vias é fechada por elementos visíveis
- [x] Cada extremidade de via está marcada como conectada ou inacabada
- [x] Na descida íngreme, o caminhão cheio superaquece os freios em marcha alta e não em marcha reduzida
- [x] Se houver cobertura baixa sobre a via, a câmera externa fica do mesmo lado que o caminhão (hoje falha com teto a cerca de 3 m)

## Comments

### Como ficou (29/12/2026)

- **Volta:** 641 m, com avenida, rua estreita (5 m), subida de 18%, terra e descida de 20% com 24 m de desnível. O motorista automático leva 104 s vazio e 109 s cheio.
- **Freio na descida, cheio, a 29 km/h:** 226 °C em 4ª e 116 °C em 2ª. Perde força a partir de 200 °C.
- **Extremidades inacabadas:** as duas da avenida e a da `NewStreet`. Ficam abertas até a T11.
- **Cobertura baixa:** não há nenhuma. Um cenário falha se surgir algo a menos de 7,8 m sobre uma via. A câmera não mudou: se uma tarefa futura quiser um teto baixo, precisa tratá-la.
- **Vias:** ficam em `src/Game/Village/Roads.tscn`. O terreno e os muros são gerados a partir delas, então é preciso rodar o gerador depois de mudá-las.
