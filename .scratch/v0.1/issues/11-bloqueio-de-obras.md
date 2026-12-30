# 11: Bloqueio de obras

**What to build:** Toda via inacabada termina em um bloqueio "em obras" que o jogador reconhece de longe.

**Blocked by:** [10: Vias do vilarejo](10-vias-do-vilarejo.md)

**Status:** resolved

**Tarefa no roadmap:** T11 · 2 pontos · Subagent Haiku 5.5

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] O bloqueio é uma peça reutilizável, com barreiras, cones e placa "em obras"
- [x] O caminhão não consegue atravessá-lo
- [x] Todas as vias inacabadas do vilarejo têm um bloqueio
- [x] Um teste automático falha se alguma extremidade ficar aberta
- [x] Não existe parede invisível no vilarejo

## Comments

### Como ficou (30/12/2026)

- **Peça:** `src/Game/Village/RoadworkBarrier.tscn`, com 5,4 m de largura. Uma fecha a rua estreita; duas lado a lado fecham a avenida.
- **Batida:** o caminhão cheio chega a 31 km/h e fica parado no bloqueio.
- **Via nova:** nasce como inacabada, e os cenários falham enquanto ela não tiver um bloqueio no fim.
