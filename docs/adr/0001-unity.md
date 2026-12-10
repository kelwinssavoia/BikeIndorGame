---
status: accepted
---

# Unity como engine do jogo

Em 9 de dezembro de 2026, escolhemos Unity para desenvolver o jogo pessoal integrado à bicicleta ergométrica. A prioridade é reaproveitar modelos, cenas, animações, ferramentas e sistemas da comunidade e combiná-los num editor visual. Three.js favorecia o protótipo web com leitura serial direta e Godot oferecia uma alternativa aberta, mas o ecossistema de assets preparados para Unity pesou mais para este projeto.

A primeira versão será offline no computador, com a televisão como tela e entrada da bike separada da lógica do jogo.

Na configuração local de 9 de dezembro de 2026, a base foi fixada em Unity 6.7 LTS (`6000.7.0f1`), Editor ARM64 para Apple Silicon, URP e C#. O projeto `Game/` usa o template Universal 3D e mantém as versões dos pacotes no manifesto e no lockfile. O Codex é a ferramenta de programação; o Unity Editor cuida da montagem das cenas e da execução. O primeiro alvo de desenvolvimento é macOS.
