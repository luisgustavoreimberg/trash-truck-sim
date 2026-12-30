# 19: Teste completo da versão

**What to build:** O usuário joga a v0.1 completa e confirma se ela cumpriu seu objetivo.

**Blocked by:** [11: Bloqueio de obras](11-bloqueio-de-obras.md), [12: Pisos do vilarejo](12-pisos-do-vilarejo.md), [17: Painel de direção](17-painel-de-direcao.md), [18: Início e fim do turno](18-inicio-e-fim-do-turno.md), [21: Arte do vilarejo](21-arte-do-vilarejo.md)

**Status:** ready-for-human

**Tarefa no roadmap:** T19 · 5 pontos · Sessão principal, com o usuário

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] O usuário recebeu um roteiro que cobre os cinco critérios da v0.1 no roadmap
- [ ] Os problemas encontrados foram corrigidos ou registrados
- [ ] Valores de dinheiro, energia e XP foram calibrados
- [ ] Todos os testes automáticos passam
- [ ] **O usuário confirmou** os cinco critérios

## Limitações conhecidas até a T10

- O controle só foi testado com eventos simulados. Falta testar com um de verdade.
- Um único golpe de volante, de um lado ao outro até o fim, a 50 km/h e cheio, pode tombar.
- Freio totalmente superaquecido, cheio, na rampa de 25%: segura por pouca margem, sem teste.
- `dotnet build -c Release` compila o jogo como Debug. Rever antes de exportar.
- Ao fechar o jogo, aparece um aviso de 2 objetos não liberados, vindo do áudio.

## Limitações conhecidas da T14

- Lixeira e braço não têm colisão: o caminhão atravessa a lixeira.
- De trás, na câmera padrão, quase não se vê a lâmina do compactador.
- As tolerâncias de alinhamento e os tempos do ciclo ainda não foram avaliados pelo usuário dirigindo.
- Só a chegada à primeira parada é testada dirigindo. Nas outras, o cenário começa com o caminhão já encostado.
- Com o volante todo virado e a lixeira no limite da frente, um pneu pode atravessar a haste do braço na imagem. Não foi conferido.

## Limitações conhecidas da T15

- As tolerâncias da vaga e a dificuldade de entrar de ré ainda não foram avaliadas pelo usuário dirigindo.
- A sétima parada fica antes da usina no sentido da volta: depois de descarregar, é preciso voltar ou dar outra volta.
