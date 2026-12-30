# 09: Ajuste e decisão

**What to build:** O usuário dirige o protótipo com um roteiro curto, pede ajustes e decide se a física e a engine seguem.

**Blocked by:** [07: Cenários automáticos de física](07-cenarios-de-fisica.md), [08: Controles e câmera](08-controles-e-camera.md), [20: Som do motor](20-som-do-motor.md)

**Status:** ready-for-human

**Tarefa no roadmap:** T09 · 3 pontos · Sessão principal, com o usuário

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [ ] O usuário recebeu um roteiro com frenagem, subida, curva, terra e descida, vazio e cheio
- [ ] Os ajustes pedidos foram aplicados
- [ ] **O usuário decidiu:** seguir, ou reavaliar o ADR 0001
- [ ] Se aprovado, os valores dos cenários foram fixados com margem de tolerância
- [ ] Se recusado, T10 em diante não começa, exceto T13

## Notas para o ajuste

Medido na T07, mudando um valor por vez:

- **Centro de gravidade:** 5 cm mais alto já faz o caminhão, vazio ou cheio, tombar no desvio brusco. Se o ajuste pedir isso, decidir se tombar passa a ser aceitável.
- **Motor 15% mais fraco:** cheio, ele não sobe a rampa de teste (25%) nem a ladeira longa com 60% de acelerador.
- **Massa 10% menor:** cheio, ele tomba no desvio brusco.
- **Diferencial 15% mais longo:** cheio, ele não sobe a rampa nem a ladeira longa com 60% de acelerador.
- **Diferencial 15% mais curto:** vazio, o câmbio automático reduz marcha duas vezes na ladeira longa com 60% de acelerador.
- Variações de 15% em molas, amortecedores, freios, aderência lateral e volante, e motor 15% mais forte, passam em todos os cenários.
