# Animações e adaptação do ciclista

## Estratégia

Reaproveitar bibliotecas para movimentos gerais, poses, celebração, queda e menus. Adaptar os movimentos de ciclismo ao conjunto personagem e bicicleta, combinando animação, rotação dos pedais e correção de mãos e pés.

O deslocamento pela trilha, a trajetória do salto e as colisões pertencem às regras do jogo. A animação representa essas ações e não pode aplicar um segundo deslocamento que tire o personagem da trajetória válida.

## Bibliotecas selecionadas para avaliação

| Fonte | Uso previsto | Estado e condições |
| --- | --- | --- |
| Kenney Protagonists 1.2 | Base de rig e movimentos gerais | Arquivo inspecionado; dez animações gerais; CC0; bicicleta não incluída |
| [Quaternius Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) | Poses gerais, transições e reações | Candidato; retargeting para humanoides; página lista CC0 e versões com conjuntos diferentes; não presumir que todo o catálogo esteja na edição gratuita |
| [Adobe Mixamo](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) | Movimentos gerais e alternativa de rig humanoide | Candidato; disponível com Adobe ID; uso em jogos permitido; clipes específicos de pedalada ainda não confirmados |
| [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) | Movimento humanoide, salto e reações gerais | Candidato gratuito na Asset Store, sob Standard Unity Asset Store EULA; testar a edição baixada |
| Meshy Animation Library | Animações de personagens rigados no Meshy | Plugin conectado; catálogo consultado; aplicação de animação consome créditos |
| Meshy Text to Motion | Movimento específico quando nenhum clipe servir | Avaliar necessidade, compatibilidade e resultado; não garante sozinho contatos corretos com a bicicleta |

Usar uma fonte por necessidade concreta; não importar todas as bibliotecas indiscriminadamente. Registrar os clipes escolhidos e suas licenças com o asset final. Assets obtidos em contas externas ainda precisam ser baixados e testados antes de serem marcados como prontos.

## Consulta do catálogo Meshy

Em 9 de dezembro de 2026, a busca por `bike` não retornou ações. A busca por `cycl` retornou Bicycle Crunch e Unicycle Jump Dismount. Esses nomes não confirmam uma pedalada sobre bicicleta. Bicycle Crunch não deve ser confundido com o ciclo de pedalar; a ação de desmontar de monociclo também não substitui a pose de salto da bike.

A busca por `jump` retornou movimentos gerais, como Jump Run, que exigem inspeção e adaptação. O [registro da consulta](../art/source-assets/meshy-discovery-2026-12-09.json) preserva nomes, IDs e prévias. Nenhum desses movimentos foi aplicado a um modelo do projeto.

## Movimentos necessários no MVP

| Movimento | Produção proposta | Critério de aceitação |
| --- | --- | --- |
| Posição de pilotagem | Pose adaptada ao corpo e ao quadro | Mãos no guidão, pés nos pedais, corpo sem interseções |
| Pedalar | Ciclo procedural ou clipe específico, com IK | Pernas acompanham os pedais; velocidade visual coerente com o ritmo calibrado |
| Trocar de faixa | Inclinação lateral e deslocamento do conjunto | Corpo e bike respondem juntos; sem salto lateral instantâneo |
| Curva | Inclinação e ajustes do tronco | Orientação segue a trilha; câmera permite ler a saída |
| Frear | Pose curta e inclinação controlada | Transição visível sem soltar contatos ou atravessar a bike |
| Pulo manual | Preparação, decolagem, voo e pouso | Continuidade das poses e sincronização com o salto real do jogo |
| Salto de rampa | Compressão, voo e aterrissagem | Não usar animação de corrida ou de salto a pé sem adaptação |
| Abaixar | Flexão sobre o guidão | Passa sob o galho conforme o collider e retorna à pilotagem |
| Colisão e fim | Reação curta | Não bloquear o resultado nem exigir sistema complexo de ragdoll |
| Descanso e menus | Idle, celebração e reação de biblioteca | Podem ser simplificados inicialmente |

## Rig e sincronização propostos

Usar um esqueleto humanoide compatível com o personagem escolhido e testar o retargeting antes de produzir variantes. O personagem, a bicicleta e os acessórios são assets separados. Capacete acompanha a cabeça; mãos e pés têm alvos no guidão e nos pedais.

O pacote [Unity Animation Rigging](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/index.html) fornece correções procedurais. [Two Bone IK](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/constraints/TwoBoneIKConstraint.html) é candidato para braços e pernas; não é uma biblioteca de clipes e não cria a direção artística sozinho. A versão será escolhida em conjunto com a versão do Unity.

As rodas respondem ao deslocamento virtual; a rotação dos pedais responde ao ciclo de pedalada apresentado. Não assumir que a rotação detectada pelo sensor seja diretamente a cadência do pedal. Em voo, a pose pode usar um estado próprio; pedais e rodas não precisam parar de forma brusca ao mudar de clipe.

Na proposta técnica, o Animator combina poses e transições, e a camada procedural corrige contatos e inclinações. Clipes sem deslocamento embutido são preferíveis quando o controlador já determina a posição. A seleção final depende do teste de rig.

## Validação

Testar o mesmo personagem em pilotagem lenta, rápida, troca de faixa, frenagem, pulo, rampa, agachamento e pausa. Observar a sequência pela câmera do jogo, com foco em pés deslizando, mãos soltas, joelhos atravessando o quadro, helmet clipping, escala e continuidade de pouso.

Cada novo clipe deve passar pelo teste no rig-base antes de ser usado em outro corpo. Ajustes de proporção de personagens podem exigir offsets próprios. A meta do MVP é um ciclista consistente; variedade de corpos e animações fica para depois da validação do conjunto inicial.

## Animação que roda na versão 2

A biblioteca Kenney Animated Characters Protagonists fornece os clipes Idle e Crouch. O importador extrai as rotações de cabeça e coluna e o deslocamento vertical do quadril. O jogo amostra essas curvas e mistura as poses na aproximação do galho e ao voltar à posição de pilotagem.

O pedivela completa uma volta por ciclo de pedalada. As rodas giram conforme o deslocamento percorrido e as pernas acompanham os pedais por cinemática inversa. Isso permite manter a cadência ao acionar o freio, enquanto as rodas desaceleram. Os dados utilizados em tempo de execução ficam em `Game/Assets/Trilha/Resources/RiderMotion.json`.
