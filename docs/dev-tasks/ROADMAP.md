# Roadmap e tarefas de desenvolvimento

Todas as versões do jogo, do protótipo ao lançamento. Este arquivo mostra versões, pontos e progresso. Os detalhes de cada tarefa ficam na spec e nos tickets da versão. Os termos seguem o [glossário](../../GLOSSARY.md).

**Situação atual:** pontuação da v0.1 aprovada em 28/12/2026. [Spec](../../.scratch/v0.1/spec.md) escrita. [Tickets](../../.scratch/v0.1/issues/) publicados. T01 a T10 e T20 concluídas. Física e Godot aprovados pelo usuário em 29/12/2026. Próximo passo: T11 e T12 (T13 pode andar em paralelo).

| Versão | Entrega | Situação |
|---|---|---|
| [v0.1](#v01-dirigir-e-coletar) | Protótipo da física, vilarejo, coleta, descarga, dinheiro e XP | Em andamento |
| [v0.2](#v02-economia-básica) | Combustível, desgaste, oficina, empréstimo e jogo salvo | Não iniciada |
| [v0.3](#v03-frota) | Categorias de caminhão, compra e venda, entulho | Não iniciada |
| [v0.4](#v04-serviços) | Rotas, linhas e serviços avulsos | Não iniciada |
| [v0.5](#v05-funcionários) | Contratação e turnos delegados | Não iniciada |
| [v0.6](#v06-clima-e-horário) | Chuva, neblina, dia e noite | Não iniciada |
| [v0.7](#v07-ilha-parte-1) | Periferia e Área Rural | Não iniciada |
| [v0.8](#v08-ilha-parte-2) | Cidade e Área Industrial | Não iniciada |
| [v0.9](#v09-história-e-acabamento) | História, tutorial, arte e som | Não iniciada |
| [v1.0](#v10-lançamento) | Balanceamento, desempenho e lançamento | Não iniciada |

## Como trabalhamos

1. **Definir**: resolver as decisões em aberto da versão com `/mattpocock-skills:grill-with-docs`.
2. **Especificar**: gerar a spec com `/mattpocock-skills:to-spec`.
3. **Pontuar**: planning poker das tarefas e subtarefas, com justificativa. O usuário aprova antes da execução.
4. **Dividir**: gerar os tickets com `/mattpocock-skills:to-tickets`.
5. **Implementar**: executar conforme a tabela abaixo.
6. **Validar**: testes automáticos e roteiro de teste jogado pelo usuário.
7. **Atualizar**: marcar o progresso neste arquivo.

Specs e tickets são arquivos markdown no repositório. Não usamos GitHub Issues.

### Planning poker

Os pontos medem complexidade, incerteza e risco, na escala 1, 2, 3, 5, 8 e 13. A pontuação geral é a soma das subtarefas e define como a tarefa é executada.

| Pontos | Execução | Modelo |
|---|---|---|
| 1–2 | Sessão principal, ou subagent se for repetitiva | Haiku 5.5 no subagent |
| 3–5 | Subagent, se for independente; senão, sessão principal | Sonnet 5.6 no subagent |
| 8 | Subagent dedicado, com revisão | Opus 5.6 |
| 13+ | Não executa: divide ou faz protótipo antes | — |

Na sessão principal, vale o modelo que estiver ativo nela.

## Regras que valem para todas as versões

- **Alvo:** PC Windows, um jogador, teclado e controle. Sem multiplayer.
- **Direção:** realista, porém tolerante. Peso, torque, marchas, suspensão, aderência e freios influenciam o caminhão.
- **Papel do jogador:** cabine e menus, sem andar a pé nas primeiras versões. Dirigir é sempre opcional e rende mais que delegar.
- **Coleta:** o jogador posiciona o caminhão e opera o mecanismo. Sem coletores animados no início.
- **Vias inacabadas:** toda via sem continuação termina em um bloqueio de obras. Nunca em parede invisível.
- **Código:** o núcleo, em C# puro, guarda as regras. O jogo, em Godot, cuida de física, cenas e interface. O núcleo não depende do Godot.
- **Testes:** núcleo com TDD, física com cenários automáticos mensuráveis e sensação de direção avaliada pelo usuário.
- **Idioma:** código em inglês; documentação e interface em português.
- **Visual:** low-poly estilizado, sem marcas reais. Todo pacote externo precisa permitir uso comercial e constar no arquivo de créditos.
- **Entrega:** cada versão termina jogável.

## v0.1: Dirigir e coletar

**Objetivo:** provar que dirigir e coletar é divertido, com um caminhão de lixo pequeno em um vilarejo ao lado da usina.

### Pronta quando o usuário conseguir

- [ ] Completar um turno do início ao fim, com teclado e com controle.
- [ ] Sentir diferença clara entre o caminhão vazio e o cheio na subida, na frenagem e nas curvas.
- [ ] Superaquecer os freios descendo carregado, e evitar isso usando marcha reduzida.
- [ ] Percorrer todo o vilarejo sem encontrar parede invisível, com cada via inacabada fechada por um bloqueio de obras.
- [ ] Querer jogar mais um turno.

### Etapa A: Protótipo da física (40 pontos)

Usa uma pista simples com reta, curva, rampa e trecho de terra. O resto da versão só começa depois da aprovação em T09, com uma exceção: T13, que é regra pura do núcleo e não depende da física.

- [x] [**T01 · Preparar o projeto**](../../.scratch/v0.1/issues/01-preparar-projeto.md) · 2 pontos · depende de: nenhuma
  - [x] (1) Instalar o Godot 4.8 .NET e configurar o `.gitignore`
  - [x] (1) Criar os projetos do núcleo, do jogo e dos testes, com um teste passando
- [x] [**T02 · Chassi e suspensão**](../../.scratch/v0.1/issues/02-chassi-e-suspensao.md) · 5 pontos · depende de: T01
  - [x] (3) Suspensão por raycast em cada roda, com mola e amortecedor
  - [x] (2) Pista de testes com reta, curva, rampa e terra
- [x] [**T03 · Pneus e aderência**](../../.scratch/v0.1/issues/03-pneus-e-aderencia.md) · 8 pontos · depende de: T02
  - [x] (3) Força longitudinal: tração, frenagem e patinagem
  - [x] (3) Força lateral: curva e derrapagem conforme a carga em cada roda
  - [x] (2) Aderência diferente para asfalto e terra
- [x] [**T04 · Motor e transmissão**](../../.scratch/v0.1/issues/04-motor-e-transmissao.md) · 5 pontos · depende de: T03
  - [x] (3) Curva de torque, marchas, ré e freio-motor
  - [x] (2) Câmbio automático e manual
- [x] [**T05 · Freios com aquecimento**](../../.scratch/v0.1/issues/05-freios-com-aquecimento.md) · 3 pontos · depende de: T03
  - [x] (2) Temperatura que sobe com o uso e esfria com o tempo
  - [x] (1) Perda de frenagem com o freio quente
- [x] [**T06 · Peso variável**](../../.scratch/v0.1/issues/06-peso-variavel.md) · 3 pontos · depende de: T02
  - [x] (2) Massa e centro de gravidade mudam com a carga
  - [x] (1) Controle de depuração para alternar entre vazio e cheio
- [x] [**T07 · Cenários automáticos de física**](../../.scratch/v0.1/issues/07-cenarios-de-fisica.md) · 5 pontos · depende de: T04, T05, T06
  - [x] (2) Execução dos cenários sem abrir a janela do jogo
  - [x] (3) Frenagem, subida, curva e descida com carga, com limites mensuráveis
- [x] [**T08 · Controles e câmera**](../../.scratch/v0.1/issues/08-controles-e-camera.md) · 3 pontos · depende de: T04
  - [x] (2) Teclado e controle, com direção e pedais suavizados
  - [x] (1) Câmera externa e câmera da cabine
- [x] [**T20 · Som do motor**](../../.scratch/v0.1/issues/20-som-do-motor.md) · 3 pontos · depende de: T04
  - [x] (2) Som que acompanha rotação e esforço, sem estalos
  - [x] (1) Ajuste de tom e volume por marcha e aceleração
- [x] [**T09 · Ajuste e decisão**](../../.scratch/v0.1/issues/09-ajuste-e-decisao.md) · 3 pontos · depende de: T07, T08, T20
  - [x] (2) Ajustar os parâmetros a partir dos testes do usuário
  - [x] (1) **Decisão do usuário:** seguir com a física e a engine, ou reavaliar o [ADR 0001](../adr/0001-godot-com-fisica-de-veiculo-propria.md)

### Etapa B: Vilarejo (17 pontos)

- [x] [**T10 · Vias do vilarejo**](../../.scratch/v0.1/issues/10-vias-do-vilarejo.md) · 5 pontos · depende de: T09
  - [x] (3) Pequena avenida, ruas estreitas, estrada de terra, subida e descida íngremes, em um trajeto curto
  - [x] (2) Casas simples e área de descarga da usina
- [ ] [**T11 · Bloqueio de obras**](../../.scratch/v0.1/issues/11-bloqueio-de-obras.md) · 2 pontos · depende de: T10
  - [ ] (1) Peça reutilizável com barreiras, cones e placa "em obras"
  - [ ] (1) Bloqueios em todas as vias inacabadas, com verificação de que nenhuma ficou aberta
- [ ] [**T12 · Pisos do vilarejo**](../../.scratch/v0.1/issues/12-pisos-do-vilarejo.md) · 2 pontos · depende de: T10
  - [ ] (1) Asfalto e terra ligados à aderência de T03
  - [ ] (1) Diferença visual clara entre os pisos
- [ ] [**T21 · Arte do vilarejo**](../../.scratch/v0.1/issues/21-arte-do-vilarejo.md) · 8 pontos · depende de: T10, T12
  - [ ] (3) Mais modelos: casas, comércio, usina, placas, árvores e cercas
  - [ ] (2) Distribuir pelas vias, com colisão no que parece sólido
  - [ ] (2) Caminhão: interior da cabine, luzes de freio e de ré
  - [ ] (1) Desempenho com o vilarejo completo

### Etapa C: Coleta e recompensa (27 pontos)

- [ ] [**T13 · Regras do turno (núcleo)**](../../.scratch/v0.1/issues/13-regras-do-turno.md) · 5 pontos · depende de: T01
  - [ ] (3) Paradas, capacidade do compactador e várias descargas no mesmo turno
  - [ ] (2) Encerramento completo ou com paradas pendentes
- [ ] [**T14 · Mecanismo de coleta**](../../.scratch/v0.1/issues/14-mecanismo-de-coleta.md) · 8 pontos · depende de: T10, T13
  - [ ] (3) Alinhar o caminhão à lixeira, com indicação de posição válida
  - [ ] (3) Acionar o braço, esvaziar a lixeira e devolvê-la
  - [ ] (2) Compactar e atualizar o peso do caminhão
- [ ] [**T15 · Descarga na usina**](../../.scratch/v0.1/issues/15-descarga-na-usina.md) · 3 pontos · depende de: T14
  - [ ] (2) Posicionar o caminhão e descarregar
  - [ ] (1) Registrar o peso entregue e retomar o turno
- [ ] [**T16 · Dinheiro e XP**](../../.scratch/v0.1/issues/16-dinheiro-e-xp.md) · 5 pontos · depende de: T10, T13
  - [ ] (3) Pagamento do serviço, venda de energia e XP, conforme as regras abaixo
  - [ ] (2) Detecção de colisões para o bônus de condução limpa
- [ ] [**T17 · Painel de direção**](../../.scratch/v0.1/issues/17-painel-de-direcao.md) · 3 pontos · depende de: T14
  - [ ] (2) Velocidade, marcha, carga e temperatura dos freios
  - [ ] (1) Próxima parada e paradas pendentes
- [ ] [**T18 · Início e fim do turno**](../../.scratch/v0.1/issues/18-inicio-e-fim-do-turno.md) · 3 pontos · depende de: T14, T15, T16
  - [ ] (1) Iniciar o turno e encerrar antes da hora
  - [ ] (2) Resumo com ganhos, dedução e XP

### Etapa D: Validação (5 pontos)

- [ ] [**T19 · Teste completo da versão**](../../.scratch/v0.1/issues/19-teste-da-versao.md) · 5 pontos · depende de: T11, T12, T17, T18, T21
  - [ ] (2) Roteiro de teste jogado pelo usuário, cobrindo os critérios da versão
  - [ ] (3) Correções e ajustes encontrados

**Total: 89 pontos.** As tarefas de maior risco são T03 (pneus) e T14 (coleta).

### Justificativa dos pontos e execução

| Tarefa | Pontos | Por quê | Execução |
|---|---|---|---|
| T01 | 2 | Passos conhecidos; o risco é só de instalação | Sessão principal |
| T02 | 5 | Base de toda a física; molas mal ajustadas deixam o caminhão instável | Sessão principal |
| T03 | 8 | Maior incerteza da versão; define se dirigir convence | Subagent Opus 5.6, com revisão |
| T04 | 5 | Conceitos conhecidos, mas motor, marchas e pneus se afetam | Sessão principal |
| T05 | 3 | Modelo simples de temperatura; o ajuste depende da ladeira | Sessão principal |
| T06 | 3 | Cálculo simples, com efeito direto na estabilidade | Sessão principal |
| T07 | 5 | Exige rodar a física sem janela e com resultados repetíveis | Subagent Sonnet 5.6 |
| T08 | 3 | Recursos prontos na engine; falta suavizar os comandos | Subagent Sonnet 5.6 |
| T09 | 3 | Pouco código, mas depende das impressões do usuário | Sessão principal, com o usuário |
| T10 | 5 | Inclinações e larguras precisam desafiar sem travar o caminhão | Sessão principal |
| T11 | 2 | Peça simples e repetida | Subagent Haiku 5.5 |
| T12 | 2 | Reaproveita a aderência de T03 | Sessão principal |
| T13 | 5 | Muitos casos de borda, mas é regra pura e testável | Subagent Sonnet 5.6 |
| T14 | 8 | Junta física, animação, regras e precisão de manobra | Subagent Opus 5.6, com revisão |
| T15 | 3 | Repete o padrão de posicionamento de T14, mais simples | Sessão principal |
| T16 | 5 | Regras claras; distinguir batida de contato leve é o ponto incerto | Subagent Sonnet 5.6 |
| T17 | 3 | Interface que só exibe dados existentes | Subagent Sonnet 5.6 |
| T18 | 3 | Liga partes prontas e mostra o resumo | Sessão principal |
| T19 | 5 | O volume de correções só aparece ao jogar | Sessão principal, com o usuário |
| T20 | 3 | Poucas regras, mas a qualidade do som exige ajuste de ouvido | Sessão principal |
| T21 | 8 | Muitas peças simples; o risco é o desempenho e o visual depender do gosto do usuário | Sessão principal |

### Regras de pagamento

- Uma parada pendente reduz o pagamento do serviço na mesma proporção. Exemplo: serviço de R$ 1.000 com 4 de 10 paradas pendentes paga R$ 600.
- Encerrar com paradas pendentes também elimina o bônus de XP do turno.
- A energia dos resíduos descarregados é sempre paga, por peso e tipo.
- Entulho e terra (v0.3) não geram energia, então pagam mais pelo serviço.

### Fora da v0.1

Combustível, desgaste permanente, danos, jogo salvo, funcionários, outros caminhões, clima, tráfego e arte final.

---

As versões seguintes estão em nível mais alto. Cada uma será detalhada e pontuada quando chegar a sua vez.

## v0.2: Economia básica

- [ ] Combustível e abastecimento
- [ ] Desgaste de freios, pneus, motor e suspensão, com efeito na direção
- [ ] Danos por colisão, sem deformação da carroceria
- [ ] Oficina e reparos
- [ ] Caixa da empresa, custos e empréstimo de emergência, sem fim de jogo
- [ ] Salvar e carregar

**Em aberto:** salvamento durante um turno; o que acontece quando o combustível acaba na rua; condições do empréstimo.

## v0.3: Frota

- [ ] Categorias pequeno, médio e grande
- [ ] Coleta industrial, com alguns contêineres no vilarejo
- [ ] Caminhão com báscula para terra e entulho
- [ ] Caminhão que iça caçamba de entulho
- [ ] Um serviço de entulho fixo no vilarejo, para usar os novos caminhões antes da lista da v0.4
- [ ] Comprar e vender veículos
- [ ] Garagem na base

**Em aberto:** quantidade de modelos por categoria; mercado de usados; melhorias nos veículos; onde o entulho é descartado, já que não gera energia.

## v0.4: Serviços

- [ ] Rotas predefinidas, residenciais e industriais
- [ ] Criação de rotas pelo jogador
- [ ] Linhas com rota, frequência e veículo, dirigidas pelo jogador até a v0.5
- [ ] Lista de serviços avulsos: entulho, terra e resto de obra
- [ ] XP do jogador, que aumenta os ganhos e libera serviços mais longos e complexos
- [ ] Calendário do jogo

**Em aberto:** prazos e multas; reputação; duração de um dia no jogo; como lixo não coletado se acumula.

## v0.5: Funcionários

- [ ] Contratar e demitir motoristas
- [ ] Atribuir e remover veículos, linhas e serviços avulsos
- [ ] Turnos delegados, resolvidos por simulação de tempo, custo, XP e risco
- [ ] XP próprio dos motoristas, que melhora ganhos e libera serviços
- [ ] Salários e relatórios da empresa

**Em aberto:** habilidades e traços dos motoristas; quanto dirigir rende a mais que delegar; exibir no mapa os caminhões dos funcionários.

## v0.6: Clima e horário

- [ ] Ciclo de dia e noite
- [ ] Sol, chuva e neblina
- [ ] Efeito na visibilidade e na aderência de cada piso
- [ ] Faróis e limpadores
- [ ] Efeito do clima nos turnos delegados

**Em aberto:** previsão do tempo; lama na estrada de terra; pagamento maior em condições difíceis.

## v0.7: Ilha, parte 1

- [ ] Carregamento do mapa por partes
- [ ] Periferia: ruas estreitas, subidas fortes, buracos e poucas avenidas
- [ ] Área Rural: serras, estradas de terra e casas afastadas
- [ ] Ligação das regiões com o vilarejo, a base e a usina
- [ ] Mapa e navegação até a próxima parada

**Em aberto:** tamanho da ilha; desbloqueio das regiões; ferramenta para construir as vias.

## v0.8: Ilha, parte 2

- [ ] Cidade: avenidas largas, praças, prédios e comércios
- [ ] Área Industrial: indústrias, galpões e ruas largas
- [ ] Tráfego simples
- [ ] Remoção dos bloqueios de obras que ainda separam as regiões

**Em aberto:** pedestres; leis de trânsito e multas; comportamento do tráfego em ruas estreitas.

## v0.9: História e acabamento

- [ ] Início da história: a empresa falida herdada
- [ ] Investimento da ilha em energia renovável
- [ ] Efeito visível da energia gerada na ilha
- [ ] Tutorial
- [ ] Modelos, sons e interface finais

**Em aberto:** personagens; formato da narrativa; condição de encerramento da história; música.

## v1.0: Lançamento

- [ ] Balanceamento da economia e da progressão
- [ ] Desempenho e configurações gráficas
- [ ] Configuração de controles e acessibilidade
- [ ] Tradução da interface
- [ ] Revisão das licenças e dos créditos
- [ ] Versão instalável para Windows

**Em aberto:** publicação na Steam; suporte a volante; computador mínimo.
