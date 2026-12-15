# Cenários e modelos

## Direção visual

O concept art aprovado estabelece uma floresta low poly com chão alaranjado, vegetação verde e turquesa, rochas facetadas claras, penhascos e peças simples de madeira. O ciclista tem roupa laranja, shorts escuros e capacete turquesa. Luz quente, sombras legíveis e fundo com contraste reduzido ajudam a antecipar a trilha.

As imagens são uma proposta de aparência. O personagem, a bicicleta, as rampas e a geometria da pista ilustrados não são reproduções exatas de um pacote já importado.

![Vista principal](../art/concept/trilha-gameplay-v1.png)

![Ações](../art/concept/trilha-acoes-v1.png)

## Primeiro cenário

Uma floresta com variações de clareira, encosta e travessia de água. São ambientes do mesmo bioma e da mesma biblioteca visual. A primeira sequência contém curva automática, buracos deixando apenas uma faixa livre, tronco, galho baixo, curva com frenagem e salto de rampa com destino visível.

As faixas são indicadas por sulcos ou diferenças sutis no piso, acompanhando as curvas. Não usar três estradas separadas, marcações de rodovia ou trilhos. A decoração deixa livres a visibilidade dos obstáculos, as faixas alcançáveis e a área de pouso.

## Assets efetivamente disponíveis

| Pacote | Conteúdo conferido | Arquivo e estado |
| --- | --- | --- |
| [Kenney Nature Kit](https://kenney.nl/assets/nature-kit) 2.1 | 329 modelos, cada um disponível em GLB, FBX e OBJ; licença CC0 no arquivo | [ZIP](../art/source-assets/nature-kit.zip) e [inventário](../art/source-assets/nature-kit-inventory.json) com a seleção usada no cenário |
| [Kenney Animated Characters Protagonists](https://kenney.nl/assets/animated-characters-protagonists) 1.2 | Quatro corpos base e dez arquivos de animação, em GLB e FBX; licença CC0 no arquivo | [ZIP](../art/source-assets/animated-characters-protagonists.zip) e [inventário](../art/source-assets/animated-characters-protagonists-inventory.json) com as partes e animações adaptadas ao ciclista |

O Nature Kit inclui árvores, rochas, penhascos, vegetação, troncos, cercas, pontes e peças de caminhos. Exemplos conferidos: `log`, `log_large`, `log_stack`, `bridge_wood`, `fence_simple`, `ground_pathBend` e `sign`. Os 329 modelos não incluem três versões diferentes do mesmo objeto na contagem; são 329 por formato.

Os personagens incluem corpos pequeno, médio, grande e feminino. As dez animações gerais são attack, crouch, death, idle, jump, kick, punch, run, shoot e walk. A existência de jump ou crouch não significa um movimento pronto de ciclista montado.

## Plano de produção original

| Elemento | Origem principal | Adaptação ou criação |
| --- | --- | --- |
| Árvores, pedras e grama | Kenney Nature Kit | Selecionar variações, ajustar paleta e composição |
| Penhascos e margens | Kenney Nature Kit | Conectar peças e evitar emendas na visão da câmera |
| Cercas e pontes | Kenney Nature Kit | Montar, ajustar comprimento e colisões |
| Troncos | Kenney Nature Kit | Definir altura de salto e collider justo |
| Galhos baixos | Árvores e madeira da comunidade | Compor ou criar variante específica; garantir altura de passagem |
| Trilha de três faixas | Construção própria sobre percurso curvo | Geometria contínua, inclinação, sulcos, conexões e colliders precisos |
| Buracos | Construção própria | Superfície realmente vazada ou solução equivalente com profundidade visível e colisão coerente |
| Rampas | Modelo artístico via Meshy e ajuste da geometria funcional | Dimensões e collider final controlados pelo jogo; validar decolagem e pouso |
| Placas | Placa-base do Nature Kit ou variante Meshy | Criar símbolos de curva, perigo e salto, de boa leitura |
| Ciclista | Corpo Kenney primeiro | Ajustar proporções, roupa, rig e posição na bike; Meshy se necessário para variante visual |
| Capacete | Meshy | Peça separada, encaixável e coerente com o concept art |
| Bicicleta | Modelo comunitário candidato | Avaliar estrutura, separar rodas/pedais e adaptar cores; Meshy se precisar de substituição |
| Água e cachoeira | Materiais e efeitos no Unity | Superfícies simples, transparência/espuma e partículas; não dependem de um modelo completo |
| Poeira e pouso | Partículas no Unity ou pacote compatível | Efeitos curtos, periféricos e econômicos |
| HUD e avatares | UI própria com ícones reutilizáveis | Perfil, recordes e avisos legíveis na TV |

O Meshy é a ferramenta escolhida para novos modelos artísticos. Geometria de gameplay continua exigindo controle de dimensões, conexão e colisões. Modelos gerados podem receber acabamento e correção no Blender; a biblioteca não substitui a validação de uma rampa ou de um buraco.

## Bicicleta candidata

[Bicycle por Poly by Google](https://poly.pizza/m/19VoUuA2pcN) está listado em OBJ/GLTF sob Creative Commons Attribution. É uma opção de base, não um modelo já validado para este jogo. Conferir licença exata no download, guardar atribuição e testar se rodas, pedais e guidão podem ser animados separadamente.

Se a adaptação custar mais do que produzir uma base adequada, seguir o brief de bicicleta do [plano Meshy](meshy-production.md). Não gerar personagem fundido à bicicleta: a montagem precisa manter movimento independente.

## Padrão de aceitação de um asset

- Aparência coerente com a paleta, as proporções e a simplicidade dos kits escolhidos.
- Escala em metros e orientação consistente; pivôs adequados à função.
- Malha sem faces quebradas, partes essenciais fundidas ou detalhes que impeçam a animação.
- Rodas, pedais e acessórios separados quando precisarem se mover.
- Materiais compatíveis com URP e texturas empacotadas no projeto.
- Collider simplificado e ajustado à percepção do jogador.
- Origem, autor, URL, licença, versão, modificações e eventual tarefa Meshy registrados.
- Inspeção em câmera de gameplay, não apenas no visualizador isolado.

Orçamentos de polígonos, texturas e quantidade de objetos serão fixados depois da medição na máquina alvo. O concept art não estabelece um orçamento de renderização.

## Organização proposta

Os ZIPs originais e inventários ficam em `art/source-assets/`. Os conceitos e referências ficam em `art/concept/`. Assets gerados devem guardar arquivo de origem, exportação e metadados em `art/generated/`, organizados por objeto. Na criação do Unity, separar o conteúdo original de terceiros das variantes e prefabs do jogo.

Uma ficha por asset deve registrar: identificador, finalidade, origem, licença, arquivo, estado, versão, partes móveis, materiais, colisões, dependências e validação. Para Meshy, incluir prompt, referências, modelo de geração, task ID, crédito previsto/efetivo e alterações posteriores.

## Fontes e evidências

Consulta em 9 de dezembro de 2026. Os inventários locais contêm os nomes dos modelos e os textos de licença dos arquivos baixados. As [referências do concept art](../art/concept/asset-references-v1.json) preservam as distinções entre referência visual, candidato e asset efetivamente inspecionado.

## Assets usados no primeiro protótipo

| Conteúdo | Origem e adaptação | Arquivo usado no jogo |
| --- | --- | --- |
| Árvores, pedras, tufos, flores e arbustos | Nature Kit 2.1, Kenney, CC0. Seleção de dez modelos OBJ, com cores de vértice adaptadas para renderização em lotes. | `Resources/ForestKit.bytes` |
| Cabeça e camisa | Animated Characters Protagonists 1.2, Kenney, CC0. Partes do corpo médio extraídas em pose de referência e encaixadas no ciclista. | `Resources/ForestKit.bytes` |
| Bicicleta e capacete | Geometria procedural local para esta versão. Quadro, rodas, pedais e capacete acompanham a pose articulada. | `Scripts/Cyclist.cs` |
| Solo, buracos, água, rampas de tábuas e placas | Geometria local gerada a partir dos mesmos trechos e medidas utilizados pelas regras de passagem. | `Scripts/Forest.cs` |
| Poeira e áudio de manobra | Partículas reutilizadas e sinais sintetizados no jogo. | `Scripts/TrailDust.cs` e `Scripts/TrailAudio.cs` |

Os caminhos de runtime são relativos a `Game/Assets/Trilha/`. O script `art/tools/bake_kenney.py` reproduz a biblioteca de malhas a partir dos ZIPs originais deste repositório. As licenças e URLs estão nos inventários em `art/source-assets/`. A consulta ao catálogo Meshy não encontrou modelos de capacete ou rampa com esses termos. A versão jogável usa as peças procedurais, sem consumo de créditos.

## Arte presente na versão 2

| Elemento na partida | Origem e aplicação |
| --- | --- |
| Bosque, rochas e vegetação rasteira | Modelos comunitários [KayKit Forest Nature Pack](https://kaylousberg.itch.io/kaykit-forest) e [Kenney Nature Kit](https://kenney.nl/assets/nature-kit). As cores do atlas acompanham as malhas, agrupadas por trecho. O GLB de trabalho do KayKit vem desta [cópia do acervo](https://github.com/Station-Sciences/bot-crossing/blob/72afc69ee2d42f2b6b88b41296f1ea9b23e03f83/public/assets/forest.glb). |
| Terra e piso da mata | Texturas de cor e um mapa de normais para a terra, a partir dos acervos [Red Dirt Mud 01](https://polyhaven.com/a/red_dirt_mud_01) e [Forest Ground 04](https://polyhaven.com/a/forest_ground_04), da Poly Haven, sob [CC0](https://polyhaven.com/license). A chuva altera a resposta da superfície à luz. |
| Capacete e tronco caído | Geometria Meshy T2 com acabamento local. Os arquivos GLB e as fichas de geração ficam em [art/generated](../art/generated). |
| Ciclista | Cabeça, camisa e curvas de animação do Kenney Animated Characters Protagonists. Rodas, pedais e articulações respondem à simulação. |
| Paredões, cachoeira e buracos | Geometria própria acompanha o relevo da pista. Cada buraco tem bordas, taludes e fundo, com comprimento entre 2,5 e 8 m. A colisão consulta o mesmo contorno utilizado para recortar a pista. |

Para reconstruir as malhas agrupadas e as curvas de animação a partir das fontes locais, execute `uv run --with pillow python art/tools/bake_kenney.py` na raiz do projeto.

### Rosto do ciclista masculino (0.3.1)

A cabeça e os olhos usam a malha e as texturas de **Male_Adult_07**, da biblioteca Microsoft Rocketbox. A adaptação para a bicicleta inclui encaixe do pescoço, gola e fitas do capacete, união das texturas ao uniforme e novos pesos de animação. A licença MIT acompanha o aplicativo em StreamingAssets/Licenses. [Modelo de origem](https://github.com/microsoft/Microsoft-Rocketbox/tree/0943055db6ec570bcef9f2c8b41c9e5467c808f9/Assets/Avatars/Adults/Male_Adult_07) · [Licença distribuída](../Game/Assets/StreamingAssets/Licenses/Microsoft-Rocketbox.txt)

## História · BREU

A malha das estradas, os abrigos, as ruínas, a infraestrutura elétrica e os efeitos da tempestade são gerados no Unity. O modo reutiliza as bicicletas, os ciclistas e os veículos do projeto. O acabamento de desgaste na roupa fica ativo durante BREU.

As texturas externas em `Game/Assets/Trilha/Resources/Breu/` vêm da Poly Haven, sob [CC0](https://polyhaven.com/license).

| Origem | Autoria | Arquivos locais |
| --- | --- | --- |
| [Cracked Concrete](https://polyhaven.com/a/cracked_concrete) | Dimitrios Savva | `cracked_concrete_diff_2k.jpg` e `cracked_concrete_nor_gl_2k.jpg` |
| [Cracked Concrete Wall](https://polyhaven.com/a/cracked_concrete_wall) | Dimitrios Savva e Rico Cilliers | `cracked_concrete_wall_diff_2k.jpg` |
| [Cedar Bridge Sunset 1](https://polyhaven.com/a/cedar_bridge_sunset_1) | Dario Barresi | `Front.jpg`, panorama com 4096 pixels de largura |
