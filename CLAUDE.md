# Trash Truck Simulator

Jogo de simulação de coleta de resíduos em Godot 4.8 com C#. Versões, regras gerais, planning poker e progresso ficam em `docs/dev-tasks/ROADMAP.md`. Leia antes de planejar ou implementar, e atualize ao concluir uma tarefa.

## Projeto e comandos

- `src/Core`: regras do jogo em C# puro. Nunca referencia o Godot.
- `src/Game`: projeto Godot (física, cenas e interface). Usa o núcleo.
- `tests/Core.Tests`: testes do núcleo.

O Godot 4.8 .NET fica em `D:\Tools\Godot\Godot_v4.8-stable_mono_win64\`. No terminal, use o executável `_console.exe` dessa pasta, chamado de `<godot>` abaixo. Execute a partir da raiz:

- Compilar tudo: `dotnet build` ou `.\dev-scripts\build.bat`
- Testar o núcleo: `dotnet test`
- Testar a física: `.\test-physics.cmd` (compila, roda os cenários sem janela, mostra os valores medidos e sai com 1 se algo falhar; a variável `GODOT` troca o executável)
- Jogar: `.\dev-scripts\run.bat` (compila e abre o jogo; a variável `GODOT` troca o executável)
- Gerar os modelos de novo, depois de mudar `src/Game/Art` ou as vias em `src/Game/Village/Roads.tscn` (o terreno e os muros seguem as vias): `dotnet build` e depois `<godot> --headless --path src/Game res://Art/BuildModels.tscn`
- Abrir o editor: `<godot> --editor --path src/Game`
- Rodar sem janela por alguns quadros: `<godot> --headless --path src/Game --quit-after 10`

## Agent skills

### Issue tracker

Specs e tickets são arquivos markdown em `.scratch/`, versionados no Git. Não usar GitHub Issues. See `docs/agents/issue-tracker.md`.

### Triage labels

Os cinco nomes padrão, sem alterações. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` e `docs/adr/` na raiz. See `docs/agents/domain.md`.
