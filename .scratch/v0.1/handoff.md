# Handoff: v0.1, antes da T16

Escrito em 30/12/2026 para uma sessão nova. Vale até a T16 ser concluída; depois disso, confie no roadmap e apague este arquivo.

## Leia primeiro

1. `CLAUDE.md`: comandos e regras.
2. `docs/dev-tasks/ROADMAP.md`: progresso, pontos e modelo por tarefa.
3. `.scratch/v0.1/issues/16-dinheiro-e-xp.md`, "Pagamento e XP" e a parte de testes em `.scratch/v0.1/spec.md`, e "Regras de pagamento" no roadmap.
4. Os comentários no fim dos tickets 13, 14 e 15: como ficou cada parte.

## Onde estamos

- T01 a T15 e T20 concluídas. Falta: T16, T17, T18, T21 e T19.
- O usuário dirigiu a descarga da T15 e aprovou a manobra em 30/12/2026.
- Ele ainda não comentou o alinhamento às lixeiras nem os tempos do ciclo do braço (T14).
- No código da T15 (`53c5c2f`): `dotnet build` sem avisos, 20 testes do núcleo e 956 checagens de física passando.
- Os commits da T15 e o deste handoff estão só na `develop` local, sem push. O último push, da T14, foi autorizado por ele.

## Próxima tarefa: T16, dinheiro e XP

5 pontos. O roadmap prevê um subagent Sonnet 5.6. O usuário ainda não deu o sinal verde para começá-la: a pergunta foi feita, e ele pediu este handoff.

O que já existe:

- `src/Core/Shift.cs`: `End`, `IsEnded`, `PendingStops`, `DeliveredKg`. `End()` devolve só verdadeiro ou falso; não há resumo.
- `src/Game/Main.cs`: cria um único turno ao abrir o jogo, com as sete paradas do vilarejo, e nada no jogo o encerra. Começar e encerrar turnos pelo jogo é a T18.

O que falta:

- **Núcleo:** valor do serviço, tipo de resíduo com preço, colisões registradas no turno, resumo e o acumulado de dinheiro e XP entre turnos. `CollectionStop` só tem o peso, sem tipo.
- **Jogo:** não há nenhuma detecção de colisão do caminhão. Separar batida de contato leve é o ponto incerto da tarefa.

Cuidados:

- A força mínima de uma colisão relevante não está definida: a spec a deixa para calibrar. Os valores de dinheiro, energia e XP são calibrados na T19; escolha provisórios e diga ao usuário quais são.
- A spec pede testar pagamento e XP pelo resumo do turno, sem testes separados.
- `Route` aceita a mesma parada duas vezes, e uma coleta tira as duas das pendentes. Isso distorceria a proporção paga. A rota do vilarejo não repete paradas.
- As sete paradas somam 2.750 kg e a capacidade é de 2.500 kg: o turno completo exige duas descargas.
- `Unload` aceita o compactador vazio e entrega zero. É comportamento aprovado, com teste.
- A colisão do caminhão são duas caixas, e o braço e as lixeiras não têm colisão.

## Como o usuário trabalha

- Escreve em português e quer respostas em português. Código e comentários de código em inglês; documentação e interface em português. Os nomes seguem o `GLOSSARY.md`.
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
- **Caminhão preso:** com o braço ou a descarga em ação, `Truck.IsHeld` zera o acelerador e freia. Um cenário que dirige nessa hora não sai do lugar.
- **Carga de teste:** a tecla `C` alterna entre cheio, vazio e a carga do turno. As duas primeiras mudam só o peso do caminhão, não o turno.
- **Modelos:** gerados por código em `src/Game/Art` e salvos em `.res`. O gerador reescreve todos; restaure com `git checkout` os que não mudaram de fato.
- **Colisão no vilarejo:** `CheckVillageShapes` reprova forma de colisão sem malha visível, inclusive uma área de detecção com `CollisionShape3D` dentro de `Village`.
- **Piso:** todo corpo em que as rodas passam precisa do metadado `surface`.
- **Raios nos testes:** um raio exatamente na emenda entre pedaços de pavimento pode passar por ela. Desvie dos múltiplos de 1 m.
- **Tempo da suíte:** `test-physics.cmd` corta em 200 s simulados.
- **Entrada:** `Input` é global, então os cenários que injetam eventos usam janelas de tempo que não se sobrepõem.
- **Duas suítes ao mesmo tempo:** só em cópias separadas de `src/Game`, porque o log é o mesmo.
- **Suíte pelo Git Bash:** `cmd.exe //c ".\\test-physics.cmd"`. Confira se saiu `APROVADO`.

Um hook resume saídas longas de ferramentas. Prefira saídas curtas, com `grep`.
