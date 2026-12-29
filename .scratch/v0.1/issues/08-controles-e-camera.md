# 08: Controles e câmera

**What to build:** O jogador dirige pela pista com teclado ou controle, vendo o caminhão por fora ou da cabine.

**Blocked by:** [04: Motor e transmissão](04-motor-e-transmissao.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T08 · 3 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] Aceleração, freio, direção, ré, marchas e troca de câmera funcionam no teclado e no controle
- [ ] A direção e os pedais do teclado são suavizados
- [ ] No controle, os comandos são graduais
- [ ] A troca entre teclado e controle dispensa reiniciar o jogo
- [ ] A câmera externa não atravessa o cenário
- [ ] A câmera da cabine permite enxergar a via
- [ ] Pelo teclado, segurar a velocidade com toques no freio aquece os freios em uma descida longa, em vez de só travar as rodas
