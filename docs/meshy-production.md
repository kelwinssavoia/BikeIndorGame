# Produção de modelos com Meshy

## Decisão e conexão

Usar o plugin **Meshy 3D no Codex** para produzir os modelos artísticos que faltarem. Reaproveitar os assets comunitários existentes e aplicar Meshy às lacunas de identidade visual ou aos objetos cuja adaptação não compensar.

A conexão foi configurada pelo usuário e verificada em 9 de dezembro de 2026. Consultas de saldo e catálogo funcionaram. O plugin retornou plano Pro, downloads ilimitados e **1.780 créditos disponíveis**. A informação inicial de mais de 2.000 créditos foi substituída para o planejamento pelo saldo efetivamente retornado nessa consulta. Nenhum crédito foi consumido nesta etapa.

O [snapshot](../art/source-assets/meshy-discovery-2026-12-09.json) guarda os valores e resultados. O saldo não representa uma reserva para o projeto e deve ser consultado novamente antes da produção. O jogo final usa arquivos exportados e funciona offline, sem chamar Meshy durante a partida.

## O que produzir primeiro

| Prioridade | Asset | Motivo e condição |
| --- | --- | --- |
| 1 | Capacete turquesa separado | Elemento importante do concept art que ainda não temos validado no conjunto |
| 2 | Rampa de madeira estilizada | Peça visual própria; o volume de colisão e a trajetória do jogo serão ajustados separadamente |
| 3 | Galho baixo ou arco de árvore | Produzir se as peças do Nature Kit não derem uma silhueta de obstáculo clara |
| 4 | Bicicleta de trilha | Gerar se a bicicleta comunitária candidata não permitir uma adaptação adequada |
| 5 | Ciclista ou variação de roupa | Gerar somente se adaptar o corpo-base não atingir a direção visual |
| Posterior | Totens, troféus, pontos de descanso e marcos | Reforçar identidade depois de validar o movimento e o cenário inicial |

As prioridades são um plano de produção, não tarefas de geração já iniciadas. Geometria de trilha, conexões, recortes de buraco, limites de curva e colliders precisam de precisão funcional. O modelo visual gerado deve se ajustar a essa geometria, com acabamento no Blender ou montagem procedural quando necessário.

## Custos consultados pelo plugin

| Operação | Créditos na consulta |
| --- | ---: |
| Text to 3D preview com parâmetros padrão | 20 |
| Texturizar o preview com parâmetros padrão | 10 |
| Image to 3D com textura, parâmetros padrão | 30 |
| Image to 3D sem textura, parâmetros padrão | 20 |
| Remesh | 5 |
| Verificar rig | 1 |
| Rig, incluindo caminhada e corrida informadas pelo plugin | 5 |
| Aplicar animação | 3 por ação |
| Text to Motion | 3 em Swift ou 10 em Prime |

Esses preços são um snapshot dos parâmetros padrão. Geometria, modelo de textura, resolução e opções alteram o custo. O aplicativo web e o plugin/API também podem apresentar operações com regras diferentes; para esta integração, usar a consulta do próprio plugin, e não estimar pelo preço de uma tela do site. [Referência de custos da API e plugins](https://help.meshy.ai/en/articles/16815622-how-many-credits-does-each-meshy-api-task-cost).

Exemplo de planejamento: duas previews padrão, um refinamento e um remesh somariam 55 créditos nos valores consultados. Isso não garante uma peça pronta: correções, referências, textura adicional ou novas tentativas podem aumentar o total. Não há compromisso de gastar todo o saldo nem de obter uma quantidade fixa de modelos.

## Fluxo de produção

1. Escolher um asset da matriz e conferir se já existe uma opção reutilizável adequada.
2. Definir dimensões, partes móveis, paleta, finalidade e enquadramento no jogo.
3. Preparar referência isolada do objeto; a imagem de um cenário inteiro não deve virar um único modelo fundido.
4. Consultar saldo e preços; selecionar os modelos de geometria e de textura da geração conforme as opções do plugin. A seleção inicial ainda está pendente.
5. Gerar uma versão de geometria ou modelo de teste, preservando o identificador da tarefa para acompanhar e evitar repetição acidental de cobranças.
6. Inspecionar forma e estrutura antes de investir em textura, rig ou variantes. Para bike, verificar furos do quadro, rodas e pedais independentes; para personagem, verificar membros e neutral pose.
7. Fazer remesh e texturização quando a geometria for aproveitável. Não usar redução de polígonos como substituto de separar partes móveis.
8. Em personagens, verificar compatibilidade de rig antes de rigar; então escolher clipes ou movimento específico quando necessário.
9. Exportar formato adequado e guardar originais. FBX é o caminho inicial proposto para Unity; GLB pode ser preservado como fonte e exigirá importador compatível no projeto.
10. Corrigir pivôs, escala, orientação, materiais, encaixes e malha no Blender quando necessário. Configurar colliders no Unity e testar na câmera real de gameplay.
11. Registrar prompt, modelo, parâmetros, task ID, data, custos, arquivos, licença aplicável e adaptações. Marcar como aceito somente após validar no jogo.

## Briefs iniciais prontos para geração

Os textos abaixo são briefs de trabalho. A escolha dos modelos de geração e dos parâmetros será feita antes da primeira solicitação.

### Capacete

> A single stylized low-poly mountain bike helmet, turquoise teal shell, dark charcoal straps, simple readable vents, rounded friendly proportions matching a compact cartoon cyclist. Separate accessory only, no head, no body, no bicycle, no background scenery, no text or logos. Clear open underside for fitting onto a character head. Flat-color game asset with simple materials, suitable for a warm low-poly forest cycling game in Unity. Preserve a simple silhouette visible from a third-person chase camera.

Encaixar sobre a cabeça do corpo escolhido antes de produzir outras variações. As tiras não podem atravessar o rosto ou impedir o rig.

### Rampa

> A single modular low-poly wooden mountain bike launch ramp, warm orange-brown timber planks on a simple sturdy frame, broad riding surface, readable smooth upward takeoff profile. Stylized simple geometry matching a low-poly forest game. No cyclist, no bicycle, no terrain, no signs, no scenery, no text. Separate object, flat colors, minimal ornamental detail. Intended for an arcade trail runner; final dimensions and collision surface will be adjusted in the game engine.

A largura final corresponde às faixas usadas pelo trecho. Validar perfil de decolagem, bordas e ângulo; a geração não define automaticamente um salto possível.

### Bicicleta caso a base comunitária não atenda

> A single stylized low-poly pedal mountain bicycle with a simple teal tubular frame, two distinct black tires, flat handlebar, dark saddle, visible crank and pedals. Friendly readable proportions for a compact stylized humanoid rider. No person, no motor, no kickstand, no panniers, no terrain, no text or logos. Preserve the open spaces in the frame and wheel interiors. Wheels, crank, pedals and handlebar need independent moving parts for game animation; any fused output will require separation and correction. Flat-color materials matching a warm forest arcade game.

Solicitar partes separadas no prompt não garante que elas venham corretas. A aceitação depende de inspeção e correção da estrutura.

## Consulta de 9 de dezembro de 2026

Conexão validada e catálogo consultado. Nenhum modelo específico do jogo foi gerado, baixado ou cobrado no Meshy. As animações disponíveis ainda não confirmam o ciclo de pedalada montada; ver [plano de animação](animation.md).

## Modelos usados na partida de 10 de dezembro de 2026

O plugin Meshy gerou os dois objetos com o modelo **T2**, a **5 créditos por objeto**. A consulta após a geração mostrou 1.770 créditos, uma diferença de 10 créditos. O capacete acompanha a cabeça do ciclista e o tronco aparece como obstáculo de salto. Os materiais foram aplicados no Unity.

| Objeto | Pedido de geometria | Arquivos de produção |
| --- | ---: | --- |
| Capacete de MTB | 1.800 triângulos | [Ficha com prompt e ID](../art/generated/helmet/source.json) · [GLB](../art/generated/helmet/source.glb) |
| Tronco com casca e raízes | 2.200 triângulos | [Ficha com prompt e ID](../art/generated/log/source.json) · [GLB](../art/generated/log/source.glb) |

## Onça-pintada da versão 3

O plugin gerou a geometria T2 por 5 créditos e a pelagem Meshy 7 em 2K por 10. A verificação quadrúpede custou 1 crédito. O rig custou 5 e incluiu o clipe Running. A conta passou de 1.770 para 1.749 créditos, totalizando **21 dos 1.000 créditos disponíveis para esta revisão**. A versão distribuída inclui o FBX animado e a textura de pelagem. A [ficha de produção](../art/generated/jaguar/source.json) reúne os IDs das etapas. O [GLB texturizado](../art/generated/jaguar/source.glb) e o [arquivo de corrida do Meshy](../art/generated/jaguar/run.zip) preservam as fontes.

## Onça adulta e animações da v4

A revisão usa uma nova malha T2, pelagem Meshy 7 em 2K e um rig quadrúpede. O jogo combina três clipes do catálogo do Meshy, Leopard-Idle01, Leopard-Pounce01 e Leopard-Run. O FBX em uso tem 15.458 triângulos. A câmera acompanha a posição do animal e o salto da margem para a trilha é sincronizado com o clipe de bote.

O custo adicional foi de 30 créditos (5 de geometria, 10 de textura, 1 de verificação, 5 de rig e 9 pelas três animações). Com os 21 créditos da v3, o uso da onça chegou a 51 do orçamento de 1.000. O saldo após a operação foi de 1.719. Os modelos, as animações originais e os IDs estão na [ficha de produção](../art/generated/jaguar-v4/source.json). O [importador do Unity](../Game/Verification/BakeJaguar.cs) prepara o modelo, os clipes e as referências de altura das patas a partir desses arquivos.

## Animações da onça na v5

O mesmo rig quadrúpede recebeu quatro clipes da biblioteca Meshy. O primeiro combina deitar e levantar. O jogo mantém a pose deitada enquanto a cauda se move, toca a subida na passagem da bicicleta e combina os clipes de impulso, voo e pouso com a corrida da v4. O importador mede a posição das patas para cada clipe. As quatro animações custaram 12 créditos. O saldo passou de 1.719 para 1.707 e o gasto acumulado com a onça chegou a 63 dos 1.000 autorizados. [Arquivos de origem e IDs](../art/generated/jaguar-v5/source.json)

## Fauna da trilha

Os quatro modelos foram gerados com Meshy T2 e texturizados em 2K com Meshy 7. A corrida do veado usa a animação quadrúpede Deer-Run da biblioteca do Meshy, aplicada ao seu rig. O voo da arara e o movimento da cobra são animados no jogo. Os identificadores de origem estão em [source.json](../art/generated/fauna-v7/source.json). A preparação offline usa bake_wildlife.py para as quatro malhas e bake_deer_gait.py no Blender para as 24 poses do veado. A etapa consumiu 69 créditos, sendo 60 pelos modelos texturizados e 9 pela verificação de rig, rig e animação do veado.

O saldo medido caiu de 1.707 para 1.638. Com os 63 créditos já usados na onça, o gasto acumulado dentro do orçamento de 1.000 chegou a 132 créditos.
