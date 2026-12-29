# Trash Truck Simulator

Jogo de simulação de coleta de resíduos em Godot 4.8 com C#. Versões, regras gerais, planning poker e progresso ficam em `docs/dev-tasks/ROADMAP.md`. Leia antes de planejar ou implementar, e atualize ao concluir uma tarefa.

## Projeto e comandos

- `src/Core`: regras do jogo em C# puro. Nunca referencia o Godot.
- `src/Game`: projeto Godot (física, cenas e interface). Usa o núcleo.
- `tests/Core.Tests`: testes do núcleo.

O Godot 4.8 .NET fica em `D:\Tools\Godot\Godot_v4.8-stable_mono_win64\`. No terminal, use o executável `_console.exe` dessa pasta, chamado de `<godot>` abaixo. Execute a partir da raiz:

- Compilar tudo: `dotnet build`
- Testar o núcleo: `dotnet test`
- Testar a física: `dotnet build` e depois `<godot> --headless --path src/Game --fixed-fps 60 res://Scenarios/PhysicsScenarios.tscn` (sai com 1 se algum cenário falhar)
- Jogar: `dotnet build` e depois `<godot> --path src/Game`
- Abrir o editor: `<godot> --editor --path src/Game`
- Rodar sem janela por alguns quadros: `<godot> --headless --path src/Game --quit-after 10`

## Agent skills

### Issue tracker

Specs e tickets são arquivos markdown em `.scratch/`, versionados no Git. Não usar GitHub Issues. See `docs/agents/issue-tracker.md`.

### Triage labels

Os cinco nomes padrão, sem alterações. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` e `docs/adr/` na raiz. See `docs/agents/domain.md`.
