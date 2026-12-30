# 09: Ajuste e decisão

**What to build:** O usuário dirige o protótipo com um roteiro curto, pede ajustes e decide se a física e a engine seguem.

**Blocked by:** [07: Cenários automáticos de física](07-cenarios-de-fisica.md), [08: Controles e câmera](08-controles-e-camera.md), [20: Som do motor](20-som-do-motor.md)

**Status:** resolved

**Tarefa no roadmap:** T09 · 3 pontos · Sessão principal, com o usuário

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] O usuário recebeu um roteiro com frenagem, subida, curva, terra e descida, vazio e cheio
- [x] Os ajustes pedidos foram aplicados
- [x] **O usuário decidiu:** seguir, ou reavaliar o ADR 0001
- [x] Se aprovado, os valores dos cenários foram fixados com margem de tolerância
- [x] Se recusado, T10 em diante não começa, exceto T13

## Notas para o ajuste

Medido na T07, mudando um valor por vez:

- **Centro de gravidade:** 5 cm mais alto já faz o caminhão, vazio ou cheio, tombar no desvio brusco. Se o ajuste pedir isso, decidir se tombar passa a ser aceitável.
- **Motor 15% mais fraco:** cheio, ele não sobe a rampa de teste (25%) nem a ladeira longa com 60% de acelerador.
- **Massa 10% menor:** cheio, ele tomba no desvio brusco.
- **Diferencial 15% mais longo:** cheio, ele não sobe a rampa nem a ladeira longa com 60% de acelerador.
- **Diferencial 15% mais curto:** vazio, o câmbio automático reduz marcha duas vezes na ladeira longa com 60% de acelerador.
- Variações de 15% em molas, amortecedores, freios, aderência lateral e volante, e motor 15% mais forte, passam em todos os cenários.

## Comments

### Primeira avaliação do usuário (29/12/2026)

1. **Peso:** parece um caminhão leve, bom para o porte pequeno e médio.
2. **Volante:** no ponto.
3. **Freio e acelerador:** boa resposta.
4. **Motor:** sem falta de força.
5. **Vazio e cheio:** bom comportamento conforme o peso.
6. **Câmera:** quer movê-la para ver outros ângulos do caminhão.
7. **Tombamento:** quer que tombe se abusar muito, com efeito pêndulo em trocas seguidas de direção.
8. **Decisão:** física muito boa. Aprova o Godot **se** for possível um low poly detalhado.

#### Feito em resposta

- Câmera externa gira com o botão direito do mouse ou o analógico direito.
- Parte da carga balança de lado. Trocas seguidas de direção acumulam balanço e podem tombar o caminhão cheio. Isso muda o critério da T06 (cheio escorrega antes de tombar): ele continua valendo para curva mantida e desvio único, não para abuso repetido.
- Medido com teclas simuladas no pátio, cheio: tombou em 7 de 15 zigue-zagues entre 40 e 60 km/h, e em um caso bastou jogar o volante de um lado ao outro uma vez a 50 km/h. Vazio, a 28 km/h ou com o volante mantido, não tombou.
- Cercas, lixeiras e sacos da amostra ainda não têm colisão.
- Amostra visual no próprio jogo: caminhão, rua com casas, luz e sombras. Não é a arte final.

#### Falta

- [x] O usuário dirige de novo e confirma tombamento, câmera e visual
- [x] Decisão final sobre o Godot
- [x] Fixar os valores aprovados nos cenários

### Decisão do usuário (29/12/2026)

Aprovou o tombamento, a câmera e o visual: o projeto **segue com o Godot e com a física própria**. Os valores aprovados estão fixados nos cenários, com 10% de tolerância. Mudá-los exige dirigir e aprovar de novo.
