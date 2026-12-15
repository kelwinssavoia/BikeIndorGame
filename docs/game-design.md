# Visão e regras do jogo

## Experiência principal

Pedalar controla o avanço por uma trilha infinita. O jogador interpreta obstáculos, muda de faixa, salta, se abaixa e freia usando um controle. A combinação de esforço, leitura do percurso e execução de manobras sustenta o desafio e a disputa por recordes.

O primeiro modo usa a estrutura consolidada dos runners de três faixas, com identidade de mountain bike e trilha sinuosa. O cenário deve incentivar a curiosidade pelo próximo trecho e oferecer adrenalina nos saltos, sem depender de aceleração ilimitada.

## Ciclo de uma tentativa

1. Selecionar ou criar um perfil local.
2. Escolher desafio de recorde ou trilha livre, dificuldade e entrada real ou simulada.
3. Conferir a calibração da bike e iniciar a preparação.
4. Pedalar e executar ações, atravessando trechos de dificuldade crescente.
5. Usar recuperação quando necessário e retomar com preparação.
6. Encerrar por colisão, saída de pista ou decisão do jogador.
7. Ver resultado, comparação com recorde pessoal e posição no ranking local.

## Deslocamento e três faixas

As faixas esquerda, central e direita são posições laterais na mesma trilha. As três acompanham uma curva ou subida em conjunto. O jogo conduz a direção longitudinal; o jogador escolhe a faixa, sem precisar girar livremente o guidão virtual para acompanhar o caminho.

A mudança de faixa é uma transição perceptível, rápida e controlável. Não deve atravessar obstáculos de forma invisível ou se transformar em um teletransporte. O intervalo mínimo entre ações, a possibilidade de trocar duas faixas seguidas e os ajustes no ar serão testados no protótipo.

## Direção livre na Costa do Farol

Na corrida, a bike pode ocupar qualquer posição entre os dois guarda-corpos. O analógico esquerdo controla o ângulo da bicicleta em relação à estrada. Ao soltar o analógico, a direção se estabiliza. A velocidade tende a levar a bike para fora da curva. Contornar por dentro encurta o caminho e sair do asfalto reduz a velocidade.

O jogador pode escolher qualquer um dos cinco níveis na largada. A cadência média dos rivais sobe de 60 RPM no Fácil para 78 no Médio, 94 no Difícil, 106 no Elite e 120 no Expert. As provas duram de uma a cinco voltas, respectivamente. O jogo sugere a próxima dificuldade ao alcançar o pódio no Fácil, os dois primeiros lugares no Médio ou a vitória nos demais níveis.

Cada rival tem seu próprio ritmo, com pequenas variações ao longo da prova e uma arrancada nos 64 m finais. Os rivais antecipam a ultrapassagem quando se aproximam de uma bike lenta ou parada. Nos níveis mais altos eles oscilam menos na pista, procuram a parte interna das curvas e sustentam mais velocidade nelas.

A resistência do ar reduz o ganho de velocidade acima de 110 RPM para todos os participantes da corrida. Tanto o gatilho RT quanto o scroll chegam a 200 RPM na simulação. Pedalar no vácuo de outro ciclista aumenta em 8% a velocidade desejada. Para ultrapassar, é preciso sair de trás da roda.

O minimapa representa a volta inteira. Os avisos de proximidade usam a distância ao redor do circuito, inclusive quando dois ciclistas estão em voltas diferentes. A classificação considera toda a distância acumulada. Depois que o jogador cruza a linha, o placar mostra os tempos de quem terminou e a distância restante dos demais naquele instante.

## Mapeamento de controle proposto

| Entrada | Ação |
| --- | --- |
| Sensor de pedalada ou scroll do mouse | Acelerar e sustentar o avanço |
| Direcional ou analógico esquerdo | Trocar de faixa |
| A | Pular |
| B ou comando para baixo | Abaixar o corpo sobre a bicicleta |
| Gatilho esquerdo | Frear |
| Y no controle ou F no teclado | Ligar ou desligar o farol |
| Menu | Pausar ou acessar descanso |

O teclado terá equivalentes e uma simulação de pedalada. O mapeamento deve permitir remapeamento e ajustes de sensibilidade. Não são necessárias ações com o analógico direito na primeira versão; a câmera acompanha automaticamente.

## Ritmo e velocidade

O sensor informa passagens do ímã, não velocidade pronta, resistência ou watts. Após calibração, o jogo transforma esse movimento em velocidade virtual. Ao instalar o sensor no pedal, pode-se calcular a cadência do pedal; em outra peça, a rotação medida precisa de uma relação ou calibração específica.

São grandezas separadas: ritmo medido, velocidade virtual, meta mínima de ritmo e limite de velocidade da curva. O freio pode baixar a velocidade virtual mesmo se a pedalada continuar. O cenário não acelera sozinho para mascarar uma pedalada lenta.

A dificuldade cresce com a distância ativa. A meta mínima aumenta por etapas até um teto. A velocidade máxima visual e a complexidade dos obstáculos também têm limites próprios. Após o teto, a variedade de sequências mantém o desafio, sem exigir aumentos ilimitados de ritmo.

Os valores de início, incrementos, tetos e resposta do freio são parâmetros de ajuste. A referência inicial é uma pedalada confortável escolhida pelo usuário, não um teste de esforço máximo. Nenhum programa de treinamento foi definido.

Na transmissão virtual, cada volta de pedal avança 6,45 m quando a velocidade se estabiliza com o freio solto. O scroll ajusta a entrada em ciclos/min, com passo configurável por perfil. A aproximação dos obstáculos leva a velocidade em conta para antecipar o aviso de manobra.

## Clima e visibilidade

A trilha passa por clareira, mata fechada, chuva, pôr do sol e noite, em zonas de 128 m e com transição gradual. A copa fecha nos trechos de mata, o chão molha com a chuva e o farol acompanha a bicicleta quando o jogador o aciona. A trilha livre oferece escolha de ambiente inicial. O desafio de recorde começa na clareira para todos os perfis.

## Contagem de 10 segundos

Em travessia normal, permanecer abaixo da meta inicia uma contagem de 10 segundos. O aviso precisa ser legível na televisão e acompanhado de sinal sonoro discreto. Uma recuperação estável do ritmo cancela a contagem. Pequenas oscilações serão tratadas com suavização e tolerância, cujos parâmetros serão testados.

Ao esgotar o tempo com velocidade inferior à metade da velocidade equivalente à meta, uma onça surpreende o ciclista. Nos demais casos, a tentativa entra em recuperação. A contagem só existe quando a meta está ativa; não é usada durante preparação, pausa, recuperação, voo ou frenagem exigida pelo percurso.

## Regras por situação

| Situação | Exigência de ritmo | Velocidade e resultado |
| --- | --- | --- |
| Travessia normal | Meta mínima e tolerância de 10 segundos | Pedalada determina avanço, com teto |
| Aproximação de curva técnica | Meta mínima suspensa | Aviso de frenagem antecipado |
| Curva técnica | Meta mínima suspensa | Respeitar limite de velocidade do trecho |
| Saída de curva | Meta volta gradualmente | Pequena transição antes da cobrança |
| Aproximação de rampa | Condição do trecho sinalizada | Velocidade de lançamento deve ser alcançável dentro do teto |
| Voo | Meta mínima suspensa | Trajetória coerente com o lançamento; ajustes laterais limitados são propostos |
| Pouso | Breve tolerância | Recuperar controle antes do próximo desafio |
| Pausa ou recuperação | Sem cobrança | Mundo, distância competitiva e pontuação congelados |
| Preparação | Sem cobrança | Sem risco de colisão ou avanço competitivo |

Um aviso de aceleração não pode coexistir com uma ordem de frear. A transição entre regras é determinada pelo trecho e apresentada ao jogador.

## Obstáculos e saltos

| Desafio | Resposta esperada | Condição de passagem |
| --- | --- | --- |
| Buracos em uma ou duas faixas | Desviar ou executar um pulo permitido | Deve existir uma solução alcançável |
| Tronco baixo transversal | Pulo manual | Decolagem e aterrissagem livres |
| Galho baixo | Abaixar sobre o guidão | Cabeça e corpo recolhidos passam; personagem permanece sobre a bike |
| Rampa e vão | Aproximar com velocidade adequada e saltar pela rampa | Destino visível e aterrissagem possível |
| Curva fechada | Frear antes da entrada | Limite claro e tolerância ajustável |

Saltos de rampa devem transmitir altura, velocidade e risco com câmera, som e cenário, respeitando a escala arcade escolhida. O personagem continua apoiado no guidão e nos pedais conforme a pose; a animação não determina sozinha o deslocamento físico.

Inicialmente, uma colisão relevante, queda em buraco ou saída de pista encerra a tentativa. Vidas, escudos, manobras especiais e proteção contra pequenos erros são possibilidades posteriores.

## Geração de percurso

Compor trechos preparados e validados: curvas, retas curtas, subidas, sequências de buracos, troncos, galhos, rampas e zonas de transição. A ordem, a decoração e as faixas ocupadas variam conforme as regras do desafio.

O gerador precisa considerar a velocidade, a câmera, a ação anterior, a faixa alcançável, o estado de salto e o espaço de pouso. Não pode exigir simultaneamente ações incompatíveis, como abaixar durante um salto obrigatório. Curvas e relevo não podem ocultar um obstáculo até ser tarde demais para reagir.

As conexões entre trechos preservam largura, posição, orientação e continuidade da superfície. Mudanças de regra recebem uma área de antecipação. O cenário infinito reutiliza peças sem criar emendas visíveis ou crescimento ilimitado de objetos.

## Descanso e retomada

Descanso faz parte da sessão. Há intervalos programados e solicitação manual a qualquer momento. Frequência e duração ainda serão ajustadas com o usuário.

Pausa ou recuperação congela a posição, o estado dos obstáculos, a contagem de ritmo, o tempo ativo, a distância e a pontuação. Não concede metros gratuitos nem remove um obstáculo à frente. Uma retomada oferece preparação e tratamento seguro da situação interrompida; a solução exata para pausa no ar ou durante uma curva será validada no protótipo.

Trechos de recuperação programados devem ser inseridos em posições seguras e previsíveis no desafio. Ao voltar, a cobrança de ritmo retorna gradualmente. O jogador pode encerrar a sessão sem perder o histórico já salvo.

## Perfis e competição offline

Cada perfil guarda nome, emblema, ciclista, bicicleta, pintura do quadro, uniforme, preferências, calibração, histórico de tentativas e melhores resultados. O provador permite combinar os oito modelos de ciclista com as oito bicicletas e escolher o desenho e a cor de cada peça. O número nas costas pertence ao personagem. As escolhas visuais mantêm as regras de desempenho e as categorias de ranking. Não há cadastro online, autenticação ou serviço remoto necessário para jogar.

O desafio de recorde combina uma semente de percurso com uma versão de conteúdo e regras. Semente igual sem versão igual não garante percurso comparável. A trilha livre terá sua própria categoria e registrará a semente usada.

O indicador principal é a distância ativa. Pontuação adicional por desafios superados, sequências limpas e eventuais rotas opcionais será ajustada depois. Uma travessia só pontua uma vez; saltar parado ou durante descanso não gera bônus repetível.

As categorias de ranking distinguem desafio, versão de regras, dificuldade, assistências e origem da entrada. Tentativas com pedalada simulada não se misturam às feitas com sensor. Alterar uma configuração relevante durante a tentativa deve encerrar ou recategorizar seu resultado, conforme política a definir.

O ranking mede desempenho no jogo. Como o sensor não mede carga ou potência, os resultados não representam uma comparação exata de esforço físico. Calibrações diferentes também afetam a comparação; os perfis e ajustes precisam ficar registrados com cada tentativa.

## Apresentação

Câmera em terceira pessoa, levemente elevada, com personagem menor que a área útil de antecipação. O cenário principal é uma floresta estilizada com terra alaranjada, vegetação verde e turquesa, rochas facetadas e madeira simples. Obstáculos contrastam com o piso e mantêm silhueta clara.

Durante a pilotagem, a interface mostra a cadência atual em RPM, a velocidade efetiva em km/h e o mínimo de pedalada. As instruções de manobra ficam em placas da trilha. A contagem vermelha aparece ao pedalar abaixo do mínimo e some ao recuperar o ritmo. Distância e recordes ficam disponíveis no resultado e no histórico. Som reforça ritmo, alerta de curva, salto, pouso e recorde sem depender apenas de cor.

## Depois da primeira versão

Exploração, missões, história, progressão de equipamentos, regiões desbloqueáveis e outros biomas são direções futuras. Fantasma pessoal, manobras avançadas e competição online também ficam fora do primeiro recorte.

## Deslizamentos, passagens e perseguições (regras v3)

- No deslizamento, uma faixa ganha um morro de terra de 2,35 m com subida e descida contínuas. O ciclista inclina com a superfície e perde velocidade na subida. Uma placa identifica a faixa transitável. As duas faixas restantes ficam bloqueadas por rochas por oito metros.
- A passarela de madeira cruza as três faixas, apoiada nas margens. O tabuleiro baixo se prolonga por três metros. O ciclista deve se abaixar antes da entrada e manter a postura até a saída.
- A onça entra pela margem e segue a bicicleta. O ritmo de entrada e a calibração do perfil determinam a meta, limitada a 112% do ritmo confortável, arredondada para ciclos/min inteiros. A fuga exige acumular 2,6 segundos na meta com o freio solto. Abaixo da meta, parte do progresso se perde. Se a onça alcançar o ciclista, a tentativa termina.
- Cada grupo de doze trechos reserva dois deles à perseguição. Os demais combinam seis tipos de manobra. A dificuldade controla tanto a distância entre manobras quanto o tempo para despistar a onça (9, 8 ou 7 segundos). O ritmo mínimo habitual fica suspenso durante a perseguição. Pausas e descanso congelam o tempo do encontro.
- Os rankings identificam estas regras como versão 3. O histórico das versões anteriores mantém suas categorias.

## Leitura de pilotagem e emboscada (v4)

A onça fica em uma posição fixa na margem enquanto a bicicleta se aproxima. Após a passagem, o bote dura 1,45 s e desemboca na corrida. A fuga usa 7,5 segundos acumulados na cadência solicitada. Reduzir o ritmo faz o progresso recuar. A perseguição pode continuar além do trecho de entrada. Curva e voo suspendem a cobrança de cadência e o relógio de captura. A captura ocorre após 20 s de tempo ativo no Passeio, 18,5 s no Esporte e 17 s no Intenso.

O deslocamento continua ligado à cadência e à transmissão. A câmera aproxima o solo e abre o campo de visão progressivamente com a velocidade. O vento responde à velocidade efetiva. O filtro periférico e o som de pulso acompanham a ameaça da onça.

Nas curvas técnicas, o aviso antecipa a distância de reação e frenagem. O painel central indica a direção, o limite de 24 km/h, a velocidade atual e o excesso a reduzir. A pressão de freio entra e sai gradualmente. Manter pressão suficiente durante a curva estabiliza a velocidade perto do limite quando a pedalada sustenta esse ritmo.

## Distância de perseguição e saltos (v5)

A onça descansa deitada na margem. A cauda acompanha uma onda articulada até a ponta. Ao passar pela toca, o ciclista se levanta nos pedais e a onça se ergue, toma impulso, cruza a lateral da pista e aterrissa. O retrovisor acompanha a corrida depois do pouso. A distância longitudinal começa em 4,2 m. Acima da meta de fuga, a vantagem cresce mais depressa quanto maior a diferença de cadência. Abaixo dela, ou freando, a onça se aproxima. Alcançar 1,3 m encerra a tentativa. Acumular 7,5 s na meta completa a fuga. Curvas técnicas e saltos suspendem esse cálculo.

A bicicleta balança em oposição à perna que pisa. O ciclista transfere o peso para a frente e sai do selim na fuga. Em velocidade alta ele também assume uma postura de ataque fora da perseguição. A câmera baixa, o deslocamento do chão nas bordas e o vento acompanham a velocidade efetiva. Na chuva, a água refrata localmente a imagem e o embaçamento se concentra na periferia. O HUD é composto por cima das lentes.

As placas físicas de curva e rampa aparecem respectivamente 18 e 16 m antes do ponto de manobra. A placa de curva indica o máximo de 24 km/h. Os pares vão/mínimo de rampa são 6 m a 20 km/h, 8 m a 27 km/h, 10 m a 34 km/h e 12 m a 40 km/h. A maior rampa aparece no Intenso. O comprimento do vão, o perfil da prancha e a velocidade mínima pertencem ao mesmo trecho. Nos desvios em S, uma segunda fileira de buracos bloqueia a faixa que estava livre na primeira. A faixa de saída fica a uma mudança de faixa da entrada.

## Placas de trilha e aviso de cadência

As placas de rampa trazem o pictograma de salto, a palavra “MÍNIMA” e a velocidade de decolagem em km/h. As placas de curva trazem a seta correspondente, “MÁXIMA” e o limite aplicado pela simulação. Buracos, desvio em S, subida, tronco, passarela e fauna têm pictogramas na margem.

O aviso vermelho usa o tempo que falta para a recuperação ou a emboscada por velocidade muito baixa, dentro da tolerância de dez segundos. Durante a fuga, usa a estimativa de tempo até a captura se o ciclista mantiver aquela cadência e pressão de freio. Curvas e voos suspendem a cobrança. A intensidade e o comprimento dos traços periféricos aumentam com a velocidade efetiva, e a animação avança com a distância percorrida.

## Fauna e quedas (v7)

Cada bloco de doze trechos inclui uma cobra, um veado, uma arara e uma colmeia. A cobra fica próxima ao solo e permite salto ou desvio. O veado salta de uma margem à outra. A arara cruza na altura da cabeça e permite passar abaixado. A colmeia pende de um galho sobre uma faixa. Encostar nela solta as abelhas. O enxame começa a 4,5 m, dispersa a 10 m e provoca queda ao alcançar 1 m. O mínimo de fuga respeita a calibração do jogador. Curvas e saltos suspendem a cobrança.

A fuga da onça exige 7,5 s acumulados na meta e vantagem de pelo menos 7,3 m. Uma árvore tomba atrás da bicicleta e impede a passagem do animal. O resultado de cada colisão reflete a causa da queda. Tronco e buraco projetam o ciclista para a frente, a passarela interrompe o tronco do corpo, a derrapagem na curva arrasta o ciclista para fora e os animais aplicam impactos laterais. A bicicleta e os segmentos do corpo recebem gravidade e colidem com o relevo.

## Árvore na aproximação e áreas de fauna (v8)

A árvore pertence ao trecho da onça e fica de pé na margem desde a aproximação. A distância que dispara a queda considera a cadência de fuga e a posição da bicicleta em relação ao pé da árvore. O tronco gira por 2,65 s em tempo de jogo. Altura de passagem, inclinação visível e posição das rodas determinam se a bicicleta passou a tempo. A pausa congela a queda. A câmera acompanha a bicicleta e o retrovisor mostra a trilha atrás até o fim da manobra.

Cada área recebe a mesma placa de animais. Um sorteio por área escolhe entre cobra, veado, arara, colmeia ou uma passagem tranquila. O ponto de travessia também varia. O desafio de recorde preserva a semente para comparação entre tentativas. Na trilha livre, cada partida sorteia uma nova semente. Passagens tranquilas deixam a pontuação de desafios inalterada.

## Distribuição dos obstáculos e da fauna

Cada bloco de doze trechos reserva dois para a perseguição da onça. Uma colmeia ocupa um trecho a cada dois blocos. Os outros nove ou dez trechos têm obstáculos de terreno, incluindo três setores de buracos e duas passarelas baixas. A placa de animais antecede apenas a onça e a colmeia.

Uma cobra, um veado ou uma arara pode cruzar entre manobras, sem placa e sem ocupar o lugar de um obstáculo. Há no máximo uma travessia dessas por bloco. O gerador procura espaço após a saída da manobra anterior e antes do início da próxima. Ele descarta aproximações de curva, decolagens e pousos. A travessia também pode ficar vazia, inclusive quando o ciclista ainda está fugindo. O modo de recorde reproduz o sorteio da semente da trilha.
