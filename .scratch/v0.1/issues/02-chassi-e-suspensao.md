# 02: Chassi e suspensão

**What to build:** Em uma pista com reta, curva, rampa e terra, um caminhão de formas simples cai sobre as rodas, assenta e reage ao terreno.

**Blocked by:** [01: Preparar o projeto](01-preparar-projeto.md)

**Status:** ready-for-agent

**Tarefa no roadmap:** T02 · 5 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] O veículo é construído sobre `RigidBody3D`, sem `VehicleBody3D`, conforme o ADR 0001
- [ ] Cada roda tem suspensão própria, com mola e amortecedor
- [ ] Parado em piso plano, o caminhão permanece estável, sem tremer nem deslizar
- [ ] Na rampa, a suspensão distribui o peso de forma visível
- [ ] Os parâmetros ficam em dados, separados da lógica
