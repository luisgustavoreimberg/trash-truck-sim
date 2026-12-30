# Handoff: v0.1, antes da T14

Escrito em 30/12/2026 para uma sessão nova. Vale até a T14 ser concluída; depois disso, confie no roadmap e apague este arquivo.

## Leia primeiro

1. `CLAUDE.md`: comandos e regras.
2. `docs/dev-tasks/ROADMAP.md`: progresso, pontos e modelo por tarefa.
3. `.scratch/v0.1/issues/14-mecanismo-de-coleta.md` e a seção "Coleta e descarga" de `.scratch/v0.1/spec.md`.
4. Os comentários no fim dos tickets 10 a 13: como ficou cada parte.

## Onde estamos

- Concluídas: T01 a T13 e T20. A T21 (arte do vilarejo, 8 pontos) entrou na v0.1, que soma 89 pontos.
- Última execução: 601 checagens de física aprovadas e 16 de 16 testes do núcleo. A suíte de física rodou antes dos últimos retoques da T13, que só mexeram no núcleo.
- O usuário ainda não comentou como é dirigir no vilarejo, bater no bloqueio de obras ou passar do asfalto para a terra.

## Próxima tarefa: T14, mecanismo de coleta

8 pontos, uma das duas de maior risco. O roadmap prevê um subagent Opus 5.6, com revisão. O usuário ainda não deu o sinal verde para começá-la: a pergunta foi feita, e ele pediu este handoff.

- **Regras prontas:** `src/Core/Shift.cs` tem `Collect`, `Unload`, `End`, `PendingStops`, `NextStop`, `PayloadKg`, `DeliveredKg` e `IsEnded`. `Collect` devolve o motivo da recusa (`CollectionRefusal`) ou nada.
- **Falta no núcleo:** saber se a lixeira cabe sem coletar, para avisar antes de erguer o braço. Expor uma consulta sem efeito e usá-la também em `Collect`.
- **Peso:** deve vir do núcleo. Hoje `Main.cs` sobrescreve `Truck.PayloadKg` a cada quadro de física com a escolha da tecla `C` (vazio ou cheio). A T14 precisa resolver esse conflito.
- **Turno:** `Main.cs` cria um turno de uma parada só para imprimir no console, sem guardá-lo. Não há paradas de coleta no vilarejo.
- **Rota:** `Route` aceita a mesma parada duas vezes, e uma coleta tiraria as duas das pendentes. Só importa quando a T14 montar a rota.
- **Lixeira:** já existe o modelo `src/Game/Track/Models/Bin.res`, usado só na rua de amostra e sem colisão.
- **Animação do compactador:** fica nesta tarefa, não na T21.

## Como o usuário trabalha

- Responde em português e quer respostas em português. Código em inglês; documentação e interface em português.
- Commits na `develop`; `main` é a principal. Commit local ao fim da tarefa é o costume; cada push até aqui foi autorizado por ele, um a um.
- Tickets em `.scratch/`, sem GitHub Issues.
- Fluxo por ticket: cenário falhando, implementação, mutação que prove o teste, commit, duas revisões em paralelo (Standards e Spec, subagents só de leitura), correções, ticket `resolved`, roadmap atualizado, commit e relatório com `## Standards` e `## Spec`.
- Ele avalia dirigindo. Entregue um roteiro curto com teclas e o que observar.

## Perguntas antigas, sem resposta

- Manter o repositório público?
- Trocar o e-mail pessoal dos commits pelo anônimo do GitHub? A troca reescreve o histórico e exige push forçado.

## O que não está óbvio no código

- **Direção aprovada:** `CheckApprovedHandling` fixa dez medidas com 10% de tolerância. Se falhar, a direção mudou: não ajuste o número sem o usuário dirigir e aprovar.
- **Tombamento:** o resultado é sensível aos valores `PayloadSwing*`. Mudanças pequenas trazem de volta o tombamento em um desvio único.
- **Colisão do caminhão:** são duas caixas que não acompanham o visual, e a física aprovada depende delas. Cuidado ao pôr um braço com colisão.
- **Modelos:** gerados por código em `src/Game/Art` e salvos em `.res`. O terreno e os muros do vilarejo seguem `src/Game/Village/Roads.tscn`. Depois de mudar qualquer um, rode o gerador (comando no `CLAUDE.md`); ele reescreve todos os `.res`.
- **Colisão no vilarejo:** `CheckVillageShapes` reprova forma de colisão sem malha visível. Uma área de detecção com `CollisionShape3D` dentro de `Village` também seria pega.
- **Piso:** o recurso `Surface` define aderência e cor. Todo corpo em que as rodas passam precisa do metadado `surface`.
- **Raios nos testes:** um raio exatamente na emenda entre pedaços de pavimento pode passar por ela. Desvie dos múltiplos de 1 m.
- **Tempo da suíte:** `test-physics.cmd` corta em 200 s simulados. A volta no vilarejo já usa até 180 s.
- **Entrada:** `Input` é global, então os cenários que injetam eventos usam janelas de tempo que não se sobrepõem.
- **Duas suítes ao mesmo tempo:** só em cópias separadas de `src/Game`, porque o log é o mesmo.

As limitações conhecidas do jogo estão no ticket da T19.

## Ferramentas temporárias

Ficam fora do repositório e podem sumir. Pasta: `C:\Users\Luis Reimberg\AppData\Local\Temp\claude\s\825839032369\scratchpad`

- `run.sh`: roda a suíte e compara as medidas com `baseline.log`, de antes da T10. Rode da raiz, no Git Bash. Traz caminhos fixos da pasta.
- `look.gd`: capturas do jogo em janela, de ângulos fixos. A pasta de saída vai na variável `OUT`.

Um hook resume saídas longas de ferramentas. Prefira saídas curtas, com `grep`.
