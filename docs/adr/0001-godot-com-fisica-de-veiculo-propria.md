# Godot 4.8 com C# e física de veículo própria

O jogo usa Godot 4.8 com C#, e não Unity 6, porque é gratuito, de código aberto e guarda cenas em texto, que os agentes conseguem criar e revisar diretamente. O veículo pronto da engine (`VehicleBody3D`) não foi feito para física realista, segundo a própria documentação. Por isso suspensão, pneus e transmissão serão escritos por nós sobre `RigidBody3D`.

## Consequences

- O motor de física é o Jolt, padrão do Godot para projetos 3D novos.
- A física do caminhão é o maior risco técnico da v0.1, então um protótipo dela é a primeira tarefa. Se a direção não convencer, a engine é reavaliada antes de construir o resto.
- C# no Godot 4 não exporta para navegador. Isso é aceitável, porque o alvo é PC Windows.
- O usuário dirigiu o protótipo e confirmou a decisão em 29/12/2026 (T09).
