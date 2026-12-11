# Jogo de bike indoor

Jogo pessoal para tornar o exercício na bicicleta ergométrica mais envolvente. Na corrida **Costa do Farol**, escolha sua trajetória e dispute a chegada com cinco ciclistas. Na aventura **Rota Bruta**, persiga ciclistas rivais e descubra o que aconteceu com sua irmã. O **Circuito Neon** transforma a pedalada em um jogo de ritmo numa avenida noturna. A **Trilha** é um percurso infinito em três faixas com obstáculos e perseguições de onça. A pedalada controla o avanço e o controle complementa as ações.

## Baixar e instalar no Mac

**[Baixar Bike Indoor 0.4.0 para macOS (Apple Silicon, DMG)](https://github.com/kelwinssavoia/BikeIndorGame/releases/latest/download/BikeIndoor-macOS-arm64.dmg)**

[Notas da versão 0.4.0](https://github.com/kelwinssavoia/BikeIndorGame/releases/tag/v0.4.0) · [Verificar o download com SHA-256](https://github.com/kelwinssavoia/BikeIndorGame/releases/latest/download/SHA256SUMS.txt)

Requer macOS 12 ou posterior em um Mac com chip da série M. Abra o DMG, arraste **BikeIndoor** para **Applications** e abra o jogo pela pasta **Aplicativos**. A versão usa assinatura local e o macOS pode solicitar confirmação ao abrir.

## Ciclistas, roupas e bicicletas

A versão 0.4.0 inclui oito ciclistas, oito bicicletas e um provador 3D. Escolha qualquer uma das 64 combinações e personalize o uniforme e o quadro.

![Davi, Caio, Bento, Raul, Isa, Bia, Yumi e Joana no provador do jogo](docs/imagens/elenco-unity.jpg)

1. Abra **Perfis e personalização → Personalizar ciclista** ou escolha **Criar perfil**.
2. Escolha um dos oito ciclistas. A bicicleta original acompanha o personagem até você selecionar outra. A partir daí, trocar de ciclista mantém a bicicleta escolhida. Use **Quadro** para mudar a pintura.
3. Em **Uniforme**, aplique um conjunto completo. Também dá para combinar camisa, bermuda, sapatilhas e capacete de ciclistas diferentes. Cada peça tem uma cor original e seis opções de cor. O botão **O** restaura a cor da peça.
4. Confira o resultado pelas vistas **Conjunto**, **Lateral**, **Costas** e **Rosto**. **Usar originais** restaura a bicicleta e o uniforme do personagem atual. **Cancelar** descarta a edição.
5. Escolha **Salvar alterações** ou **Criar e usar perfil**. As escolhas ficam no perfil local e valem na Trilha, no Circuito Neon, na Rota Bruta e na Costa do Farol.

Use o mouse ou escolha uma linha com ↑ e ↓ e altere o valor com ← e → no teclado ou no direcional do controle. As bicicletas têm as mesmas regras de desempenho. [Ver o provador](docs/imagens/provador-elenco.png) · [Modelos do Blender](art/generated/elenco/README.md)

## Corrida · Costa do Farol

Abra **Corrida / Costa do Farol** no menu principal para disputar a chegada com cinco adversários.

Cada volta tem 616 m. Passe pelo farol, contorne a costa, cruze a ponte e volte pela vila. Vire com o **analógico esquerdo** ou segure **←** ou **→**. Quanto mais inclinar o analógico, mais a bike vira. Use **LT** ou **Shift** para frear antes das curvas. O acostamento reduz a velocidade.

Com o **sensor USB**, a pedalada vem da bike. Na **simulação**, use o **RT** para dosar a pedalada ou ajuste o ritmo com o scroll ou Page Up e Page Down. Se combinar as duas entradas simuladas, vale o maior ritmo. O RT fica disponível quando não está atribuído a outro comando.

| Nível | Voltas | Ritmo do grupo | Objetivo |
| --- | ---: | ---: | --- |
| Estreante | 1 | 52 RPM | Chegar ao pódio |
| Esporte | 2 | 69 RPM | Chegar em 1º ou 2º |
| Elite | 3 | 86 RPM | Vencer |

O ponto turquesa no minimapa é a sua bike. Os amarelos são os rivais. As etiquetas mostram quem está à frente. Os avisos nas laterais indicam a aproximação pelos lados ou por trás. Para ganhar até 8% de velocidade no vácuo, alinhe a bike entre 2 e 8 m atrás de um rival. Saia de lado antes de encostar para ultrapassar.

Conclua o objetivo para liberar o nível seguinte. O histórico e o ranking registram as chegadas por tempo, com progresso independente por perfil e por tipo de pedalada. **Menu** ou **Esc** pausa o pelotão inteiro. Abandonar uma prova não altera os recordes.

[Pelotão na pista](docs/imagens/costa-do-farol.png) · [Ponte da enseada](docs/imagens/costa-ponte.png) · [Testes](docs/verificacao-mvp.md#costa-do-farol)

## Aventura · Rota Bruta

Abra **Aventura / Rota Bruta**. A campanha começa com o sensor USB e usa a calibração do perfil. Em **Configurar trilha**, ajuste o ritmo confortável e a dificuldade. Para mudar os pulsos por ciclo, selecione **Sensor USB** em **Pedalada**. Sem a bike, escolha **Treinar sem sensor** e aumente o ritmo pelo scroll ou Page Up. Cada perfil tem progresso separado para treino e USB.

- **Perseguição** — Entre no alcance de 16 m, alinhe a bike e segure **X** no controle ou **C** no teclado para disparar. Se a distância chegar a 32 m, o rival escapa.
- **Fuga** — Veja o rival no retrovisor e abra 17 m de vantagem. Segure **X** ou **C** para bloquear um ataque. Saia da faixa vermelha para poupar energia.
- **Recarga** — Cada metro repõe energia. As três barras vermelhas indicam a blindagem da bike. Ela volta ao máximo depois de cada confronto. A velocidade continua dependendo da pedalada.
- **Campanha** — Conclua 14 confrontos em cinco fases. O jogo salva o próximo confronto da fase em andamento. Rejogar fases anteriores preserva os desbloqueios. Na última, alterne entre **Prêmio** e **Antena** para jogar os dois desfechos.

[Perseguição a Rebite](docs/imagens/rota-bruta.png) · [Fuga de Vespa](docs/imagens/rota-bruta-fuga.png) · [Enredo e personagens, com spoilers](docs/rota-bruta.md) · [Testes](docs/verificacao-mvp.md#rota-bruta)

## Jogar no Mac

No menu inicial, selecione **Circuito Neon** para pedalar com a música ou **Iniciar trilha** para o percurso na floresta. No menu da música por notas, o botão **Perfil** permite trocar de ciclista antes da largada. O perfil inicial já usa o mouse. Durante a preparação de três segundos, gire a roda para cima para começar a pedalar. O ajuste permanece quando você solta a roda. Gire para baixo para desacelerar. O freio reduz a velocidade virtual mesmo quando você mantém o ritmo.

| Ação | Mouse ou teclado | Controle tipo Xbox |
| --- | --- | --- |
| Ajustar pedalada simulada | Scroll para cima ou para baixo, ou Page Up / Page Down | Usar o mouse junto com o controle |
| Trocar de faixa | ← / → | Direcional ou analógico esquerdo |
| Pular | Espaço | A |
| Abaixar | Segurar ↓ | Segurar B ou analógico para baixo |
| Frear | Segurar Shift esquerdo | Gatilho esquerdo, proporcional |
| Ligar ou desligar o farol | F | Y |
| Atirar ou proteger a bike na aventura | Segurar C | Segurar X |
| Pausar | Esc | Menu |
| Solicitar recuperação | R | View |

Em **Configurar trilha**, escolha o percurso, a dificuldade, o ritmo confortável e a sensibilidade do scroll. **Editar comandos** permite remapear as ações do teclado e do controle. Para navegar sem mouse, use as setas para cima e para baixo e Enter, ou o direcional e A. O menu **Perfis locais** permite criar outros ciclistas no mesmo Mac.

Com a bicicleta embalada e o freio solto, 30, 60, 90 e 120 ciclos/min correspondem a 11,6, 23,2, 34,8 e 46,4 km/h. O ritmo confortável define a meta de esforço.

O percurso passa por clareira, mata fechada, chuva, pôr do sol e noite. Para experimentar o farol logo na saída, abra **Configurar trilha**, mude **Percurso** para **Trilha livre** e avance **Ambiente inicial** até **Noite**. Ligue o farol com **F** ou **Y**.

No desafio de recorde, os primeiros trechos apresentam os buracos, a subida por uma faixa e o salto sobre o tronco. Em um **deslizamento**, siga a faixa indicada e suba o morro. Nas outras duas faixas, as rochas bloqueiam a passagem mesmo se você pular. Na **passarela baixa**, segure ↓ ou B até passar pela última viga.

A **onça-pintada** espera deitada na margem, mexendo a cauda. Quando a bicicleta passa, ela se ergue, salta da mata e corre pela faixa lateral. O ciclista sai do selim e pedala de pé. O retrovisor mostra a onça durante a corrida. Se a pedalada cair abaixo da **meta da fuga**, ela se aproxima. Acelerar pelo scroll ou pelo sensor abre distância. Mais à frente há uma árvore na margem. Quando o tronco começa a inclinar, acelere para passar por baixo antes que ele feche a pista. Se conseguir, o retrovisor mostra a árvore terminando de cair no caminho da onça. Uma curva técnica ou um salto suspende a disputa até a manobra terminar.

As **placas amarelas** antes das rampas mostram a velocidade mínima de saída. Os vãos variam de 6 a 12 m e pedem 20, 27, 34 ou 40 km/h, conforme o trecho e a dificuldade. Na placa de curva, o número é o limite máximo. No **desvio em S**, leia as duas faixas indicadas e mude de faixa entre as duas fileiras de buracos. Na chuva, gotas escorrem pelas lentes e o embaçamento é mais forte nas bordas.

Durante a pilotagem, o painel mostra a **cadência atual em RPM, a velocidade em km/h e o ritmo mínimo**. Se a cadência cair abaixo do mínimo, **Acelere** aparece em vermelho com os segundos restantes. O aviso some ao recuperar a cadência. Durante a fuga, o mínimo muda para a meta da onça. Nas curvas e nos saltos a cobrança de ritmo fica suspensa. Para frear antes de uma curva, segure Shift ou LT. Os traços nas bordas acompanham a velocidade da bicicleta.

A placa **ANIMAIS** avisa sobre uma possível perseguição da onça ou uma colmeia. Cobra, veado e arara podem aparecer sem placa, em travessias espaçadas entre as manobras. Pule a **cobra** ou mude de faixa. Deixe o **veado** cruzar pela faixa dele. Abaixe-se sob a **arara** ou desvie. Passar ao lado da **colmeia** deixa as abelhas no galho. Bater nela solta o enxame. Mantenha a meta de RPM da fuga para abrir distância até as abelhas se dispersarem.

Se os dez segundos de aviso terminarem com a bicicleta abaixo da metade da velocidade correspondente à meta, uma onça salta da mata e derruba o ciclista. Uma queda moderada de ritmo ainda permite recuperação. A perda de cada tentativa mostra o impacto e a queda física antes do resultado.

A cada doze trechos, há três setores de buracos e duas passarelas baixas, além de rampas, subidas, curvas e troncos. Os trechos de manobra têm 40 m no **Passeio**, 36 m no **Esporte** e 32 m no **Intenso**. A posição exata dos obstáculos varia dentro de cada trecho. A entrada da onça ocupa dois trechos. A perseguição continua até a fuga ou a captura. No menu de pausa, você pode encerrar e salvar o resultado.

[Ver a árvore tombar na aproximação e no retrovisor](docs/imagens/arvore-na-aproximacao.mp4) · [Ver as placas e os traços de velocidade](docs/imagens/pilotagem-placas.mp4)

![Capturas de mata, chuva, pôr do sol e noite com o farol ligado](docs/imagens/trilha-ambientes.jpg)

## Estúdio de marcação

Abra **Circuito Neon → Estúdio de marcação**. *Blue* abre com o mapa do jogo. As outras músicas do catálogo começam com uma linha do tempo vazia. Para editar um arquivo próprio, adicione-o à biblioteca e configure o BPM e a primeira batida.

- **Espaço** reproduz ou pausa. Clique na onda de cima para ir a qualquer ponto da música. Use a onda ampliada, as setas de **10 ms** e **Shift + seta** de **100 ms** para acertar a posição.
- Pressione **F** ou clique em **Marcar batida** no instante do som. O perfil USB também aceita pulsos do pedal. Arraste uma batida para corrigir seu instante. A camada **Base** vale desde a primeira volta. As camadas de uma a seis estrelas adicionam acentos nas repetições seguintes.
- Marque o início da **pedalada livre** com **I** e o fim com **O**. As batidas dentro do intervalo saem do mapa. Arraste suas bordas para ajustar a duração. **Desfazer** recupera as batidas removidas.
- Use **Cliques ligados** para ouvir a camada atual e as anteriores. O estúdio oferece reprodução a 50%, 75% e 100%. **Salvar rascunho** guarda a edição. **Testar rascunho** abre uma partida de ensaio.
- Quando aprovar o resultado, selecione **Oficializar no jogo** e confirme. O mapa passa a valer em **Jogar por notas** neste computador, com ranking próprio por versão. **Abrir pasta** mostra os arquivos JSON de rascunhos e oficiais para compartilhar a marcação ou incorporá-la a uma distribuição.

[Ver o estúdio](docs/imagens/estudio-marcacao.jpg)

## Trilha da serra

As três faixas seguem o percurso de terra, com marcas de cal nos limites e um ramal ferroviário na encosta. A estação e a locomotiva ficam ao lado da pista. A bicicleta de trilha tem suspensão dianteira, transmissão, freios a disco e rodas raiadas. Os oito ciclistas acompanham a pedalada, o salto, a esquiva e as quedas. [Ver a largada na serra](docs/imagens/trilha-serra-ferrovia.jpg)

## Circuito Neon

Em **Circuito Neon → Jogar por notas**, faça uma volta do pedal quando a nota chegar à marca turquesa. Para simular, pressione e solte **Espaço** ou o **botão esquerdo do mouse**. *Blue (Da Ba Dee)* começa a 125 BPM. As duplas pedem duas voltas próximas. Nas duas faixas douradas de pedalada livre, cada volta vale 25 pontos vezes o multiplicador. Você pode descansar nesses trechos.

Cada repetição concluída rende uma estrela, até três douradas e três azuis. Há seis segundos de descanso e uma contagem de quatro batidas antes de recomeçar. Cada estrela acrescenta 1 ao multiplicador, 5 BPM à música e novos acentos à pedalada. A primeira repetição tem 137 notas obrigatórias. Na sétima, o mapa chega a 166 notas, 155 BPM e 7×. Daí em diante, a música se repete no teto enquanto você acumula pontos.

Um acerto preciso vale 100 pontos e um acerto na borda vale 60, antes do multiplicador. Um toque fora da nota quebra o combo. Deixar uma nota passar soma um erro. O quinto erro acumulado encerra a tentativa e salva o placar no ranking. O descanso preserva os pontos, as estrelas e os erros.

As notas do piloto usam os instantes dos acentos medidos na gravação. Se a marca chegar antes do som nos seus fones ou na TV, use **Atrasar 10 ms** no menu do piloto. Se chegar depois, use **Adiantar 10 ms**. O perfil guarda o ajuste para a próxima partida.

**Biblioteca e modos de cadência** abre as outras opções do Circuito Neon.

- **Música única** repete a faixa escolhida. A meta começa em 55 RPM e sobe continuamente 1 RPM a cada quatro segundos até chegar a 80 RPM.
- **Músicas em sequência** usa a mesma subida. Ao chegar a 80 RPM, a meta volta gradualmente a 55 RPM e o ciclo recomeça. A troca de faixa preserva a progressão. As 24 músicas do ZIP tocam em ordem, de *Blue (Da Ba Dee)* a *Hello*, seguidas das importações locais configuradas.

### Adicionar músicas no Mac

1. Em **Circuito Neon**, clique em **Abrir pasta de músicas**. Copie arquivos locais MP3, OGG Vorbis ou WAV para essa pasta.
2. Volte ao jogo, clique em **Atualizar lista** e use **Faixa** (ou **Biblioteca**, no modo sequência) até aparecer a música desejada.
3. Informe o **BPM original** e o instante da **1ª batida** em segundos. Se preferir medir ouvindo, clique em **Ouvir e marcar** e depois em **Marcar batida** a cada pulso, pelo menos quatro vezes. A primeira marca define onde a reprodução começa. Marque mais batidas para refinar a estimativa.
4. Clique em **Salvar tempo**. A faixa fica disponível para jogar sozinha e entra na sequência. Ajustes e arquivos ficam no Mac e continuam disponíveis após fechar ou atualizar o jogo.

A importação usa faixas de andamento constante (60–300 BPM originais). A reprodução começa no ponto indicado e usa compassos completos de quatro batidas. Cada faixa precisa conter pelo menos um desses compassos. O ranking considera a seleção musical, a calibração das faixas e o tipo de entrada; os recordes antigos de *Boulevard* continuam na categoria original.

### Como pedalar nos modos de cadência

Comece a pedalar durante as quatro batidas de preparação. Sua cadência controla a gravação, os blocos de ritmo e a velocidade da bicicleta. A 60 RPM você ouve 120 BPM. Se reduzir para 50 RPM a música desacelera para 100 BPM. Se parar, a faixa espera e retoma do mesmo ponto quando você volta a pedalar. A mudança de velocidade também altera o tom da gravação. O áudio chega a até três vezes o BPM original da faixa. Use o sensor USB calibrado em pulsos por volta ou simule a pedalada com o scroll, Page Up e Page Down.

O painel mostra a meta e sua cadência. Cada segundo na cadência exata vale 100 pontos. A 5 RPM acima ou abaixo, vale 50. A partir de 10 RPM de diferença, a pontuação para. Cada dez segundos seguidos a até 2 RPM da meta rendem mais 100 pontos. Oito segundos consecutivos sem pontuar encerram a tentativa. Esc permite pausar, retomar ou encerrar e salvar. O ranking separa as tentativas pela seleção musical, pelo tipo de entrada e pela versão das regras.

O pacote local inclui os MP3 e a [calibração das 24 faixas](docs/circuito-neon-faixas.csv), com andamento medido, entrada em segundos e fim do último compasso jogável. A plataforma do Spotify proíbe o uso em jogos e a sincronização de gravações com mídia visual. [Política do Spotify, seção III](https://developer.spotify.com/business/documentation/policy)

O modo por notas percorre uma orla Art Déco, com cinema de esquina, hotel de varandas e roda panorâmica no píer. O ciclista divide a avenida com um cupê, um hatch, um sedã, uma picape e um crossover. As notas simples aparecem em coral, e as duplas são ligadas em turquesa. [Modelos e créditos da orla](docs/meshy-production.md#orla-do-modo-por-notas)

![Partida por notas na orla](docs/imagens/orla-notas.jpg)

Nos modos de cadência, o cenário combina peças de rua, edifícios, postes e veículos de Kay Lousberg com palmeiras do Kenney Nature Kit e hotéis, letreiros e uma roda panorâmica montados para o circuito. O ciclista aproveita os modelos e as animações já usados na trilha. [KayKit City Builder Bits, CC0](https://github.com/KayKit-Game-Assets/KayKit-City-Builder-Bits-1.0/tree/63976910ca04d16f0fc531b9c614244be8128713)

![Partida do Circuito Neon no Mac](docs/imagens/circuito-neon.jpg)

## Decisões principais

- **Engine:** Unity, escolhida pelo aproveitamento de cenários, ferramentas e sistemas da comunidade.
- **Primeira versão:** aplicativo no computador, exibido na televisão; funcionamento inteiramente offline.
- **Interação:** sensor magnético reaproveitado, ESP32 por USB e controle como o de Xbox. Entrada simulada permite desenvolver antes da chegada do hardware.
- **Competição:** perfis locais, histórico, melhores resultados pessoais e ranking no mesmo computador.
- **Esforço:** meta mínima progressiva com teto, tolerância de 10 segundos e intervalos de descanso. As exigências mudam conforme o trecho.
- **Visual:** floresta low poly, terra alaranjada, vegetação verde e turquesa e ciclistas com uniformes personalizáveis.
- **Assets:** reaproveitar a comunidade; usar bibliotecas de animação e o plugin Meshy 3D no Codex para os modelos artísticos que faltarem.

O nome do jogo ainda não foi escolhido. A base técnica é Unity 6.7 LTS (`6000.7.0f1`), URP e C#. O projeto fica em `Game/`; as versões dos pacotes ficam registradas no manifesto e no lockfile do Unity.

## Documentação

| Arquivo | Conteúdo |
| --- | --- |
| [Visão e regras](docs/game-design.md) | Experiência, controles, progressão, descanso e recordes |
| [Escopo do MVP](docs/mvp.md) | Entregas, etapas e critérios de conclusão |
| [Cenários e modelos](docs/art-assets.md) | Direção visual, inventário, procedência e peças que faltam |
| [Animações](docs/animation.md) | Bibliotecas, movimentos necessários e adaptação à bicicleta |
| [Produção no Meshy](docs/meshy-production.md) | Integração, custos consultados, prioridades e briefs |
| [Hardware e arquitetura](docs/hardware-architecture.md) | Sensor, entradas, comunicação e separação dos sistemas |
| [Decisões e pendências](docs/decisions.md) | O que está definido e o que ainda depende de teste |
| [Vocabulário](CONTEXT.md) | Termos usados no projeto |
| [Decisão da engine](docs/adr/0001-unity.md) | Motivo da escolha de Unity |
| [Ambiente local](docs/local-development.md) | Unity, Codex e comandos para desenvolver no Mac |

## Concept art aprovado como direção visual

![Vista principal da trilha](art/concept/trilha-gameplay-v1.png)

![Desvio salto agachamento e frenagem](art/concept/trilha-acoes-v1.png)

As imagens são concept arts gerados com ImageGen e referências comunitárias. A aparência orienta a produção; não são capturas de uma cena já montada no Unity. Os [prompts e referências](art/concept/asset-references-v1.json) preservam a origem da direção visual.

## Implementação e verificação

A cena `Game/Assets/Scenes/Trilha.unity` inicia o jogo no Editor e no aplicativo. A pista, o ciclista, a entrada e os menus ficam em `Game/Assets/Trilha/`. O jogo inclui modelos de Kenney, KayKit e Meshy, texturas de solo da Poly Haven, animações adaptadas do acervo de Kenney e áudio local e funciona offline.

O firmware para o ESP32 fica em `hardware/BikeSensor/`. A integração USB usa um leitor nativo macOS e um protocolo com pulsos e mensagens periódicas de estado. O [guia de hardware](docs/hardware-architecture.md) descreve a porta, a calibração e o que falta testar na bicicleta física.

Os [testes e parâmetros do MVP](docs/verificacao-mvp.md) registram as regras implementadas, as medidas no Mac de desenvolvimento e os comandos para repetir as verificações. O [ambiente local](docs/local-development.md) descreve como abrir o projeto e gerar outro build.
