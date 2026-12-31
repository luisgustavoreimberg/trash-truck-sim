# Trash Truck Simulator

Simulação de uma empresa de coleta de resíduos em uma ilha que transforma lixo em energia. O jogador herda a empresa falida, dirige os caminhões e a faz crescer. O nome entre parênteses é o usado no código.

## Language

### Operação

**Rota** (`Route`):
Sequência ordenada de paradas de coleta. Descreve só o trajeto, sem dizer quem o faz nem quando.
_Avoid_: Linha, percurso, itinerário

**Linha** (`ServiceLine`):
Operação recorrente da empresa, formada por uma rota, uma frequência, um motorista e um veículo.
_Avoid_: Rota, serviço

**Serviço avulso** (`OneOffJob`):
Trabalho único vindo da lista de ofertas externas, como a retirada de entulho de uma obra. Não pertence a nenhuma linha.
_Avoid_: Missão, contrato, linha

**Turno** (`Shift`):
Uma execução concreta de uma linha ou de um serviço avulso, feita pelo jogador ou por um funcionário. Pode incluir várias descargas e pode ser encerrado com paradas pendentes.
_Avoid_: Viagem, corrida, missão

### Ganhos

**Serviço** (`ServiceTerms`):
O que se paga por cumprir a rota de um turno: um valor em dinheiro, o XP e o bônus de condução limpa. Cada parada pendente reduz o valor e o XP na mesma proporção.
_Avoid_: Contrato, salário

**Energia** (`EnergyPay`):
O que a usina paga pelos resíduos entregues, por peso e tipo de resíduo.
_Avoid_: Venda de lixo

**Tipo de resíduo** (`WasteType`):
Classificação dos resíduos de uma parada, como residencial, que define o preço da energia por kg.

**Colisão** (`Collision`):
Choque do caminhão contra algo sólido, rápido o bastante para contar. Encostar devagar, raspar a lateral de leve e raspar o fundo não são colisões.
_Avoid_: Batida, acidente

**Condução limpa** (`CleanDriving`):
Turno com todas as paradas concluídas e nenhuma colisão. Dá um bônus de XP.

**Resumo do turno** (`ShiftSummary`):
Resultado de um turno encerrado: pagamento do serviço, dedução, energia e XP.

**Ganhos** (`Earnings`):
Dinheiro e XP acumulados dos turnos encerrados.
_Avoid_: Caixa da empresa

### Lugares

**Parada de coleta** (`CollectionStop`):
Local onde o caminhão recolhe resíduos durante um turno.
_Avoid_: Ponto de coleta, centro de coleta

**Usina** (`PowerPlant`):
Local onde os caminhões descarregam e onde os resíduos queimáveis viram energia para a ilha.
_Avoid_: Queimadouro, centro de coleta, ponto de coleta, lixão

**Base** (`Headquarters`):
Sede da empresa, com a garagem e a gestão. É vizinha da usina, mas é um lugar distinto dela.
_Avoid_: Centro de coleta, usina

**Vaga de descarga** (`UnloadingBay`):
Lugar marcado em frente à usina onde o caminhão entra de ré para descarregar.
_Avoid_: Doca, baia

**Via** (`Road`):
Caminho por onde os veículos circulam, com uma largura e um piso. Cada extremidade é conectada, quando leva a outra via ou a um lugar, ou inacabada.
_Avoid_: Pista, rota

**Bloqueio de obras** (`RoadworkBarrier`):
Fechamento visível, sinalizado como "em obras", no ponto em que uma via ainda não tem continuação. É o único modo de encerrar uma via inacabada.
_Avoid_: Parede invisível, limite do mapa

**Piso** (`Surface`):
Material de uma via ou terreno, como asfalto, terra ou grama, que determina a aderência dos pneus e a aparência da via.
_Avoid_: Chão, terreno, superfície

### Recipientes e carga

**Lixeira** (`Bin`):
Recipiente de resíduos residencial, de menor volume.
_Avoid_: Caçamba, contêiner

**Contêiner** (`IndustrialContainer`):
Recipiente de resíduos industrial, de maior volume.
_Avoid_: Caçamba, lixeira

**Caçamba de entulho** (`DebrisSkip`):
Recipiente deixado em uma obra e içado pelo caminhão.
_Avoid_: Caçamba (sem complemento), contêiner

**Carga** (`Payload`):
Resíduos que o caminhão leva em um dado momento. Muda seu peso e seu equilíbrio.
_Avoid_: Lixo a bordo, volume

**Compactador** (`Compactor`):
Compartimento de carga do caminhão de lixo, onde os resíduos são prensados.
_Avoid_: Caçamba, baú

**Braço** (`SideArm`):
Mecanismo do lado direito do caminhão de lixo que ergue a lixeira e a esvazia no compactador.
_Avoid_: Garra, elevador

**Painel de direção** (`Dashboard`):
O que o motorista acompanha na tela enquanto dirige: o caminhão, a carga, os freios e a próxima parada.

**Tampa traseira** (`Tailgate`):
Parte de trás do caminhão de lixo, que se ergue para a carga sair na descarga.
_Avoid_: Porta, portão

**Báscula** (`TipperBed`):
Compartimento de carga aberto e basculante do caminhão que transporta terra e entulho.
_Avoid_: Caçamba, carroceria
