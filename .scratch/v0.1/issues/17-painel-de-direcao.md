# 17: Painel de direção

**What to build:** Enquanto dirige, o jogador acompanha o caminhão e o turno sem abrir menus.

**Blocked by:** [14: Mecanismo de coleta](14-mecanismo-de-coleta.md)

**Status:** resolved

**Tarefa no roadmap:** T17 · 3 pontos · Subagent Sonnet 5.6

**Spec:** [v0.1](../spec.md)

## Critérios de aceite

- [x] O painel mostra velocidade, marcha e tipo de câmbio
- [x] Mostra a carga atual e a capacidade
- [x] Mostra a temperatura dos freios e alerta antes da perda de frenagem
- [x] O alerta não depende só de cor
- [x] Mostra a próxima parada e quantas estão pendentes
- [x] Os dados acompanham o estado real do caminhão e do turno
- [x] É legível nas duas câmeras

## Comments

### Como ficou (30/12/2026)

- **Painel:** `Driving/Dashboard`, no canto inferior esquerdo, com fundo escuro. Conferido em capturas das duas câmeras, em 1152x648 e 1920x1080.
- **Freios:** vale o mais quente. "(!) FREIOS QUENTES" aparece a 170 °C (`BrakeWarningC`, em `SmallTruck.tres`) e "(!) FREIOS PERDENDO FORÇA" a partir de 200 °C, quando a força começa a cair. O símbolo é "(!)" porque a fonte padrão não tem "⚠".
- **Medidas:** volta no vilarejo, 82 °C vazio e 160 °C cheio; anda e para cheio, 132 °C; descida do vilarejo em 4ª, 228 °C. O aviso vem 4,2 s antes da perda na descida longa e 2,0 s na do vilarejo. A margem é pequena dos dois lados, a avaliar na T19.
- **Carga:** mostra a que o caminhão deve levar, inclusive a de teste. Na descarga o peso real leva até 1,25 s para acompanhar.
- **Próxima parada:** nome, distância em linha reta e direção em relação ao caminhão. Os nomes estão em `Bin.DisplayName`, em `Village.tscn`.
- **Aviso da coleta:** passou a quebrar linhas entre margens laterais, para não cobrir o painel.
- **Painel de testes (`H`):** perdeu o que o painel novo mostra. Em 1152 de largura, a linha das teclas é cortada à direita.
