# 18: Início e fim do turno

**What to build:** O jogador inicia um turno, encerra quando quiser, vê o resumo e começa outro.

**Blocked by:** [14: Mecanismo de coleta](14-mecanismo-de-coleta.md), [15: Descarga na usina](15-descarga-na-usina.md), [16: Dinheiro e XP](16-dinheiro-e-xp.md)

**Status:** resolved

**Tarefa no roadmap:** T18 · 3 pontos · Sessão principal

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] O jogador inicia o turno pela interface, com a rota definida
- [x] Pode encerrar de qualquer lugar
- [x] Antes de encerrar, é avisado das paradas pendentes e da carga não entregue, e pode cancelar
- [x] O resumo mostra pagamento, dedução, energia, XP e bônus
- [x] Encerrar o turno credita os ganhos em um único `Earnings`, que acumula dinheiro e XP enquanto o jogo está aberto
- [x] Um novo turno começa com o caminhão vazio na posição inicial, mesmo se ele tombou
- [x] Tudo funciona com teclado e com controle

## Comments

### Como ficou (30/12/2026)

- **Menu:** `Shifts/ShiftMenu` tem três telas: início com a rota, confirmação e resumo. `Main` prepara, encerra e credita os turnos em um único `Earnings`.
- **Comandos:** `Esc` ou Start pede para encerrar. Setas ou direcional escolhem, Enter ou A confirma, `Esc` ou B cancela. A confirmação abre em "Continuar dirigindo".
- **A e B no menu:** o Godot 4.8 não liga esses botões a confirmar e cancelar por padrão; `project.godot` faz isso. Como também acionam o braço e a ré, os botões do caminhão só voltam a valer depois de soltos.
- **Sem pausa:** com o menu aberto, o caminhão freia e o que estava em andamento continua. Uma colisão antes de confirmar ainda conta. O aviso acompanha uma descarga em curso.
- **Novo turno:** caminhão, turno e coletor novos, lixeiras de volta ao lugar. Começa direto, sem passar pela tela de início. A câmera escolhida continua.
- **Teste:** `PhysicsScenarios.Game.cs` joga turnos no jogo real, por teclado e por controle. No turno completo, as coletas são registradas direto no núcleo, sem dirigir a rota.
