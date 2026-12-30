# 12: Pisos do vilarejo

**What to build:** O jogador distingue asfalto e terra e sente a diferença ao passar de um para o outro.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md)

**Status:** resolved

**Tarefa no roadmap:** T12 · 2 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] Cada via do vilarejo usa a aderência do seu piso
- [x] Asfalto e terra são visualmente distintos à distância
- [x] A troca de piso vale por roda, sem trancos na transição

## Comments

### Como ficou (30/12/2026)

- **Cor e aderência juntas:** o piso (`src/Game/Track/Surfaces/`) define as duas. A via só escolhe o piso.
- **Contraste:** a terra tem 2,4 vezes o brilho do asfalto. Antes tinha 1,5.
- **Troca de piso:** cada roda sente o piso em que está, sem tranco na emenda. Freando do asfalto para a terra, a desaceleração cai para 72%.
