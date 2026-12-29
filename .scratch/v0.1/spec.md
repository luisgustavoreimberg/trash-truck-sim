# v0.1: Dirigir e coletar

Status: ready-for-agent

Tarefas, pontos e progresso: `docs/dev-tasks/ROADMAP.md`. Termos: `GLOSSARY.md`.

## Problem Statement

O jogador quer operar um caminhão de lixo que se comporte como um caminhão de verdade: pesado, lento na subida, difícil de parar carregado e exigente em rua estreita. Antes de investir em frota, funcionários e uma ilha inteira, é preciso saber se dirigir e coletar é divertido por si só. Hoje não existe nada jogável que responda a isso.

## Solution

Um recorte pequeno e completo do jogo. O jogador dirige um caminhão de lixo pequeno em um vilarejo ao lado da usina, com avenida curta, ruas estreitas, estrada de terra, subida e descida íngremes. Ele cumpre um turno: posiciona o caminhão nas paradas de coleta, opera o braço, sente o peso aumentar, descarrega na usina e recebe dinheiro e XP.

A física vem primeiro, em uma pista de testes. O vilarejo só é construído depois que o usuário aprovar a direção.

## User Stories

### Direção

1. Como jogador, quero acelerar, frear e virar com teclado, para jogar sem equipamento extra.
2. Como jogador, quero dirigir com controle e comandos graduais, para manobrar com precisão.
3. Como jogador, quero que os comandos do teclado sejam suavizados, para o caminhão não reagir de forma brusca.
4. Como jogador, quero que a suspensão reaja a rampas e irregularidades, para sentir o terreno.
5. Como jogador, quero que o caminhão incline nas curvas, para perceber quando estou rápido demais.
6. Como jogador, quero que os pneus percam aderência quando exigidos demais, para precisar dosar os comandos.
7. Como jogador, quero menos aderência na terra que no asfalto, para adaptar minha direção ao piso.
8. Como jogador, quero que o motor tenha força diferente conforme a rotação e a marcha, para escolher a marcha certa na subida.
9. Como jogador, quero alternar entre câmbio automático e manual, para escolher o nível de desafio.
10. Como jogador, quero engatar a ré, para manobrar em ruas estreitas.
11. Como jogador, quero usar o freio-motor em marcha reduzida, para descer sem depender só dos freios.
12. Como jogador, quero que os freios esquentem com o uso, para que descidas longas exijam planejamento.
13. Como jogador, quero que freios quentes percam eficiência e se recuperem ao esfriar, para que meu erro tenha consequência sem encerrar o turno.
14. Como jogador, quero alternar entre câmera externa e da cabine, para escolher entre visão ampla e imersão.

### Peso

15. Como jogador, quero que cada coleta deixe o caminhão mais pesado, para sentir o progresso do turno.
16. Como jogador, quero que o caminhão cheio suba mais devagar, para planejar a ordem das paradas.
17. Como jogador, quero que o caminhão cheio demore mais para parar, para precisar antecipar a frenagem.
18. Como jogador, quero que a carga mude o equilíbrio nas curvas, para dirigir com mais cuidado quando cheio.
19. Como jogador, quero que o caminhão fique leve de novo após a descarga, para sentir o alívio.

### Vilarejo

20. Como jogador, quero uma pequena avenida, para dirigir com mais velocidade.
21. Como jogador, quero ruas estreitas, para testar minha precisão.
22. Como jogador, quero uma estrada de terra, para enfrentar menos aderência.
23. Como jogador, quero uma subida e uma descida íngremes, para testar motor e freios com carga.
24. Como jogador, quero um trajeto curto que passe por todos esses trechos, para experimentar tudo em um turno.
25. Como jogador, quero distinguir asfalto e terra visualmente, para me preparar antes de mudar de piso.
26. Como jogador, quero que toda via inacabada termine em um bloqueio de obras, para nunca bater em uma parede invisível.
27. Como jogador, quero reconhecer o bloqueio de longe, para não entrar por engano em uma via sem saída.

### Turno e coleta

28. Como jogador, quero iniciar um turno com uma rota definida, para saber o que preciso fazer.
29. Como jogador, quero saber qual é a próxima parada e quantas estão pendentes, para me orientar.
30. Como jogador, quero ver se o caminhão está bem posicionado para a lixeira, para corrigir a manobra.
31. Como jogador, quero acionar o braço eu mesmo, para operar o caminhão e não só esperar.
32. Como jogador, quero que o braço não funcione com o caminhão mal posicionado, para que a manobra importe.
33. Como jogador, quero ver a lixeira ser erguida, esvaziada e devolvida, para confirmar a coleta.
34. Como jogador, quero acionar o compactador, para completar o ciclo da coleta.
35. Como jogador, quero ser avisado quando o compactador não comportar a próxima lixeira, para decidir ir à usina.
36. Como jogador, quero descarregar no meio do turno e continuar, para terminar rotas maiores que a capacidade do caminhão.
37. Como jogador, quero posicionar o caminhão na usina e acionar a descarga, para entregar os resíduos.
38. Como jogador, quero ver o peso entregue, para entender quanta energia vou vender.
39. Como jogador, quero encerrar o turno antes de terminar, para não ficar preso a ele.
40. Como jogador, quero ser avisado das paradas pendentes e da carga não entregue antes de encerrar, para não perder dinheiro por engano.

### Recompensa

41. Como jogador, quero receber pelo serviço conforme as paradas concluídas, para que cada uma conte.
42. Como jogador, quero uma dedução proporcional às paradas pendentes, para que a punição seja justa e previsível.
43. Como jogador, quero receber pela energia dos resíduos entregues mesmo com paradas pendentes, para que o trabalho feito tenha valor.
44. Como jogador, quero ganhar XP pelo serviço, para ver minha evolução.
45. Como jogador, quero um bônus de XP por condução limpa, para ter motivo para dirigir com cuidado.
46. Como jogador, quero um resumo com pagamento, dedução, energia e XP, para entender meu resultado.
47. Como jogador, quero começar outro turno logo após o resumo, para continuar jogando.

### Painel

48. Como jogador, quero ver velocidade e marcha, para controlar o caminhão.
49. Como jogador, quero ver a carga atual e a capacidade, para planejar a descarga.
50. Como jogador, quero ver a temperatura dos freios e um alerta, para reagir antes de perder frenagem.

### Desenvolvimento

51. Como desenvolvedor, quero alternar entre vazio e cheio na pista de testes, para comparar o comportamento rapidamente.
52. Como desenvolvedor, quero ajustar os parâmetros do caminhão sem mudar a lógica, para calibrar a direção.
53. Como desenvolvedor, quero rodar os testes de física sem abrir o jogo, para detectar regressões cedo.
54. Como usuário do projeto, quero aprovar ou recusar a física antes do vilarejo, para não construir sobre uma base ruim.
55. Como jogador, quero ouvir o motor acompanhar a rotação e o esforço, para perceber quando trocar de marcha.

## Implementation Decisions

### Arquitetura

- **Núcleo:** C# puro, sem dependência do Godot. Contém o turno e as regras de carga, pagamento e XP.
- **Jogo:** projeto Godot 4.8 com C#. Contém física, cenas, comandos, câmera e interface.
- O jogo informa ao núcleo o que aconteceu, e o núcleo decide o resultado. O peso da carga vem do núcleo, e a física aplica esse peso ao caminhão.
- Os nomes no código são os do glossário.

### Física

- O veículo é próprio, construído sobre `RigidBody3D`, conforme o ADR 0001. Não usa `VehicleBody3D`.
- A suspensão usa um raycast por roda, com mola e amortecedor.
- A força de cada pneu depende da carga sobre a roda, do escorregamento e do piso. Tração e curva disputam a mesma aderência.
- O trem de força tem curva de torque, marchas, ré e freio-motor, com câmbio automático ou manual.
- A temperatura dos freios sobe com o esforço e cai com o tempo. Acima de um limite, a frenagem perde força.
- A carga altera a massa e o centro de gravidade.
- O jogador e os testes usam a mesma interface de comandos do caminhão.
- Os parâmetros do caminhão ficam em dados, separados da lógica.

### Turno

- Um turno tem uma rota, com valor do serviço e paradas de coleta. Cada parada tem um peso de resíduo.
- A capacidade é medida em peso. Uma lixeira só é coletada se couber inteira.
- Cada parada é coletada uma única vez.
- As paradas podem ser feitas em qualquer ordem. A próxima parada exibida é a primeira pendente da rota.
- O turno pode ter várias descargas. Cada uma esvazia o compactador e soma o peso entregue.
- O jogador encerra o turno quando quiser, de qualquer lugar. Não há encerramento automático.
- Um novo turno recomeça com o caminhão vazio, na posição inicial. Isso também resolve um caminhão tombado ou preso.

### Pagamento e XP

- **Serviço:** valor × paradas concluídas ÷ total de paradas. Exemplo: R$ 1.000 com 4 de 10 pendentes paga R$ 600.
- **Energia:** peso entregue × preço do tipo de resíduo. A v0.1 tem só resíduo residencial. Carga não entregue não paga.
- **XP do serviço:** segue a mesma proporção das paradas concluídas.
- **Bônus de condução limpa:** exige todas as paradas concluídas e nenhuma colisão relevante.
- Dinheiro e XP acumulam enquanto o jogo está aberto. Ainda não compram nem liberam nada.

### Coleta e descarga

- A coleta exige caminhão parado e alinhado à lixeira, dentro de uma tolerância de posição e ângulo.
- O ciclo é: posicionar, acionar o braço, esvaziar, devolver a lixeira e compactar. O peso muda quando a lixeira é esvaziada.
- O caminhão não pode sair com o braço em movimento.
- A descarga usa a mesma lógica de posicionamento, na área da usina.

### Vilarejo

- O bloqueio de obras é uma peça reutilizável, com barreiras, cones e placa "em obras". Ele é sólido.
- Cada extremidade de via é marcada como conectada ou bloqueada, o que permite verificar se alguma ficou aberta.
- A área fora das vias é fechada por elementos visíveis, como casas, muros, cercas e encostas.

### Ordem

- Primeiro a pista de testes e a física, até a aprovação em T09. As regras do turno (T13) podem avançar em paralelo.
- Se a física for recusada em T09, o ADR 0001 é reavaliado antes de continuar.

## Testing Decisions

Um bom teste verifica o que o jogador ou o jogo percebe, e não como o código chegou lá. Reorganizar o interior de um módulo não deve quebrar testes. Há apenas dois pontos de teste, confirmados com o usuário.

### Ponto 1: o turno, no núcleo

Os testes iniciam um turno, coletam, descarregam, registram colisões e encerram. Verificam carga, paradas pendentes e o resumo final. Pagamento, XP e carga não têm testes separados. O desenvolvimento é por TDD.

Casos principais:

- turno completo, com e sem colisão;
- encerramento com paradas pendentes, e sem nenhuma parada concluída;
- lixeira que não cabe no compactador;
- várias descargas no mesmo turno;
- encerramento com carga não entregue;
- tentativa de coletar duas vezes a mesma parada;
- ações depois do encerramento.

### Ponto 2: o caminhão em um cenário, no Godot sem janela

Os testes usam os mesmos comandos do jogador e verificam velocidade, posição, inclinação, temperatura dos freios, peso e estado do turno.

Casos principais:

- caminhão parado em piso plano permanece estável;
- frenagem e subida, vazio contra cheio;
- curva, vazio contra cheio;
- frenagem no asfalto contra a terra;
- descida carregado em marcha alta contra marcha reduzida, com a temperatura dos freios;
- braço bloqueado com o caminhão mal posicionado, e coleta completa quando alinhado;
- descarga na usina e retomada do turno;
- nenhuma extremidade de via aberta no vilarejo.

Até T09, os testes comparam comportamentos. Depois da aprovação, os valores são fixados com margem de tolerância. Regras que não dependem da física são testadas só no ponto 1.

### Avaliação do usuário

Sensação de direção, câmeras, visual, leitura do painel e diversão são avaliados com um roteiro jogado em T09 e T19.

### Referências anteriores

Não há testes no repositório. Os primeiros de cada ponto servirão de modelo para os seguintes.

## Out of Scope

- Combustível, desgaste permanente, danos, oficina e empréstimo (v0.2).
- Salvar e carregar (v0.2). O progresso se perde ao fechar o jogo.
- Outros caminhões, contêineres, entulho e terra (v0.3).
- Criação de rotas, linhas e lista de serviços avulsos (v0.4).
- Funcionários (v0.5).
- Clima e horário (v0.6).
- Buracos nas vias e regiões da ilha (v0.7 e v0.8).
- Tráfego e pedestres (v0.8).
- Base, história, sons além do motor e arte final. O vilarejo tem só a área de descarga da usina.
- Andar a pé, coletores animados, volante, multiplayer e deformação da carroceria.

## Further Notes

- **Pronta quando:** os cinco critérios da v0.1 no roadmap forem cumpridos.
- **Maiores riscos:** pneus e aderência (T03) e mecanismo de coleta (T14).
- **A calibrar no protótipo:** dimensões e potência do caminhão, capacidade, inclinação das ladeiras, largura das ruas, limites de temperatura, tolerância de alinhamento e força mínima de uma colisão relevante.
- **A calibrar com o turno jogável:** valores em dinheiro, preço da energia e XP.
- **Definidos nesta spec, sem discussão prévia:** XP proporcional às paradas concluídas, ordem livre das paradas, lixeira coletada só se couber inteira, carga não entregue sem pagamento, encerramento de qualquer lugar e caminhão imóvel com o braço em movimento.
