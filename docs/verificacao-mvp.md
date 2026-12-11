# Verificação do MVP no macOS

O aplicativo é `Builds/BikeIndoor.app`. A cena de entrada é `Assets/Scenes/Trilha.unity`. O build de uso normal inicia no menu de perfis e tentativas.

## Regras do protótipo de 9 de dezembro (v1)

- A roda do mouse ajusta o ritmo de 0 a 200 ciclos/min. O passo inicial é de 5 e pode ser alterado por perfil. A velocidade acompanha o ritmo com aceleração e desaceleração limitadas.
- O ritmo confortável inicial é de 60 ciclos/min. A meta começa entre 62% e 78% desse valor, conforme a dificuldade, aumenta a cada 240 m e para em 112%. A velocidade virtual máxima para em 50,4 km/h.
- Dez segundos abaixo da meta levam à recuperação. Manter o ritmo durante 0,4 s cancela a contagem. Aproximação de curva, curva, voo, pouso, pausa, recuperação e preparação suspendem a cobrança.
- O freio é proporcional no gatilho. A curva técnica indica um limite de aproximadamente 24 km/h, com margem de 1,26 km/h. A rampa indica 20 km/h para a decolagem automática.
- A recuperação pode ser solicitada a qualquer momento. A programada ocorre a cada 5,12 km, em uma posição livre de manobra. O jogador decide a duração do descanso. A retomada prepara o jogador por três segundos e preserva a posição lateral, o obstáculo e a fase de voo.
- O ranking usa a melhor distância de cada perfil para a mesma semente, modo, versão de regras, dificuldade e origem da pedalada. A ficha de tentativa preserva a calibração, a assistência padrão, o passo do scroll, a data, a distância, o tempo ativo, as interrupções, os desafios e o motivo do encerramento.
- Cinco malhas de cenário são recicladas ao longo do percurso. As rodas e os pedais têm movimentos independentes. O ciclista mantém as mãos no guidão e os pés nos pedais por articulações procedurais.

## Evidência em 9 de dezembro de 2026

| Verificação | Resultado |
| --- | --- |
| Build de distribuição | Unity 6000.7.0f1, StandaloneOSX, zero erros e zero avisos |
| Regras e percurso | 7,2 km em cada uma de três sementes. As três rotas puderam ser completadas, com 337 desafios no total. Conferidos colisões, limites, temporizadores, descanso programado e congelamento em voo e em curva. |
| Perfis e arquivos | Duas identidades, recordes e categorias separados após nova leitura do disco. Arquivo principal truncado recuperado pelo backup. |
| Entrada USB no Mac | Pseudoterminal real do macOS e biblioteca nativa do aplicativo. Pacotes fragmentados, rotação de 120 ciclos/min, parada com conexão ativa, perda de comunicação e reconexão. |
| Firmware | Compilado para ESP32 Dev Module com Arduino-ESP32 2.0.17. A imagem usou 265.985 bytes de flash e 21.904 bytes de variáveis globais. |
| Partida renderizada | Player de verificação com o mesmo jogo e dispositivos virtuais pelo Unity Input System. Scroll positivo e negativo, menu por controle, os cinco desafios e pausa no ar. Conexões de rede de saída bloqueadas durante toda a partida. O perfil de teste usa uma pasta temporária. |
| Desempenho | Mac Apple M4, Metal, 1920 × 1080, uma partida de 1.024 m com 16 desafios. Média de **59,7 fps** em 7.290 quadros, com percentil 95 de **17,1 ms** por quadro após os primeiros 12 m. |
| Avaliação física pendente | Montagem e calibração real do ímã e do ESP32, controle físico, leitura do HUD na TV e conforto do esforço durante uma sessão na bicicleta. |

## Regras e testes da revisão visual (v2)

A transmissão virtual corresponde a 2,15 m por volta da roda e três voltas da roda por ciclo de pedalada. O alvo em terreno livre é de 0,387 km/h por ciclo/min até 200 ciclos/min. O teste percorre sete cadências entre 0 e 200, deixa a bicicleta embalar e compara a velocidade observada com a prevista. O freio e a inércia interferem na velocidade instantânea.

O mesmo teste compara a colisão dos buracos com as bordas usadas pela malha, verifica comprimentos distintos ao longo de 600 trechos e confirma a migração dos controles antigos. Três percursos de 7,2 km somaram **21,6 km e 336 desafios**. A versão, a modalidade e o ambiente inicial da trilha livre entram na comparação de recordes. As categorias anteriores continuam legíveis.

O teste renderizado percorre clareira, mata fechada, chuva, pôr do sol e noite. O primeiro cenário noturno é registrado com o farol apagado. O teste aciona Y no controle e registra o feixe do guidão na pista. O [comparativo no mesmo trecho](imagens/trilha-farol.jpg) mostra o que o ciclista vê antes e depois de ligar o farol. As [capturas de ambiente](imagens/trilha-ambientes.jpg) mostram uma única partida. A medida de desempenho abaixo usa o player nativo e bloqueio de conexões de saída.

| Verificação em 10 de dezembro de 2026 | Resultado |
| --- | --- |
| Build de distribuição | StandaloneOSX, zero erros e zero avisos. Assinatura local verificada com `codesign --verify --deep --strict`. |
| Partida offline no Apple M4 | Metal, 1920 × 1080, 1.024,1 m e 16 desafios concluídos. **59,4 fps** em média, 9.564 quadros medidos e **17,2 ms** no percentil 95. |
| Entradas | O scroll aumentou o ritmo até 75 e o reduziu a 70 ciclos/min. Pausa e retomada em voo, acionamento do farol e passagem pelos obstáculos conferidos no player. |
| Canal USB | Testado no macOS por pseudoterminal, incluindo pacotes fragmentados, 120 ciclos/min, parada, desconexão e reconexão. A montagem e a calibração na bicicleta física seguem pendentes. |
| Arte local | A partir das fontes de arte e animação, o importador reproduziu byte a byte os dois arquivos usados pelo player. |

## Desafios e perseguição (v3)

O teste de regras percorreu **64,8 km e 1.662 desafios**, em três sementes e nos três níveis. Conferiu colisão nas faixas bloqueadas, a altura da faixa transitável, passagem agachada, fuga na cadência exigida, captura com a bicicleta parada, pausa durante a perseguição e fuga na velocidade máxima no nível Intenso.

| No primeiro percurso de 1.024 m da semente de recorde | Passeio | Esporte | Intenso |
| --- | ---: | ---: | ---: |
| Desafios concluídos | 23 | 26 | 29 |
| Subidas por faixa | 3 | 4 | 4 |
| Perseguições | 2 | 2 | 3 |

A versão 2 oferecia 16 desafios na mesma distância. As subidas e as perseguições estão incluídas no total de cada nível.

O player de verificação completou **1.024 m, 23 desafios e duas fugas** no Passeio com a rede de saída bloqueada. Em uma perseguição, o teste baixou o ritmo antes da entrada e voltou a acelerá-lo com o scroll. A máquina Apple M4 renderizou a partida em **1920 × 1080**, com média de **59,2 fps** em 9.848 quadros e percentil 95 de **17,1 ms**. A pausa e a retomada em voo também passaram. O build de distribuição terminou com zero erros e zero avisos. As [capturas da partida](imagens/trilha-desafios-v3.jpg) mostram a onça, a subida lateral e a passarela.

## Emboscada, frenagem e painel de pedalada (v4)

As regras foram percorridas em três sementes e três dificuldades, totalizando **64,8 km e 1.659 desafios**. O teste conferiu a manutenção da relação entre cadência e velocidade, a entrada gradual do freio, a estabilização na velocidade de curva e a antecipação de uma curva depois da rampa. A onça continua perseguindo em alta velocidade quando a bicicleta passa pelo limite físico do trecho inicial. Pausa, retomada, fuga e captura também passaram.

O modelo de 15.458 triângulos usa clipes de espreita, bote e corrida no mesmo esqueleto. A projeção da câmera foi conferida tanto na aproximação pela margem quanto no salto. O [vídeo da partida](imagens/emboscada-v4.mp4) registra a ação em tempo de jogo. As [quatro capturas](imagens/trilha-pilotagem-v4.jpg) incluem o aviso central e a barra de velocidade da curva.

No player nativo, a partida offline percorreu **1.024,1 m, 23 desafios e duas fugas**. O scroll, a pausa no ar e a retomada passaram. Em 1920 × 1080 no Apple M4, a média foi **58,1 fps** em 8.099 quadros e o percentil 95 foi **17,4 ms** por quadro, incluindo a gravação da emboscada a 15 fps. O build de distribuição para macOS terminou com zero erros e zero avisos, e a assinatura local passou em `codesign --verify --deep --strict`.

## Perseguição por distância, óculos e rampas (v5)

As nove combinações de sementes e dificuldades somaram **64,8 km e 1.658 desafios**. O teste verificou duas inversões de cadência na mesma perseguição, captura e fuga, todos os quatro mínimos de rampa, o alcance do pouso e a segunda troca de faixa no desvio em S. A verificação USB passou no pseudoterminal do macOS.

O teste de animação leu o esqueleto usado pelo jogo. Na espera, o quadril ficou a 0,60 m e a ponta da cauda percorreu até 0,79 m em relação à posição inicial. No galope, a pata dianteira mudou de posição em até 1,39 m em relação ao corpo. A pausa congelou a posição das patas. A [gravação da emboscada](imagens/emboscada-v5.mp4) e as [capturas da partida](imagens/trilha-sprint-v5.jpg) mostram o resultado no player.

A partida offline da v5 percorreu **1.024,1 m**, passou por 23 desafios e terminou com duas fugas. O teste acionou o scroll para diminuir e aumentar a vantagem na mesma perseguição, registrou a postura em pé e o retrovisor e atravessou uma rampa longa. A média em 1920 × 1080 no Apple M4 foi **57,6 fps**, com 7.869 quadros e percentil 95 de **17,4 ms**, incluindo a gravação do encontro. O build de distribuição terminou com zero erros e zero avisos. A assinatura local passou na verificação estrita do macOS.

## Placas, ritmo mínimo e traços de velocidade

O player offline percorreu 1.024,1 m, 23 desafios e duas fugas a 1920 × 1080 no Apple M4. A média foi de 58,2 fps em 7.886 quadros, com percentil 95 de 17,4 ms. O condutor de teste reduziu a cadência com o scroll, capturou o aviso de 8 segundos e acelerou até apagá-lo. A [gravação de dois trechos da partida](imagens/pilotagem-placas.mp4) mostra a queda de ritmo, a recuperação, a rampa e a curva. O teste das regras percorreu 64,8 km e confirmou o mínimo específico da perseguição e a suspensão do aviso em curva e em voo.

## Fauna, queda da árvore e ragdoll (v7)

A simulação percorreu 64,8 km e 1.659 desafios em três sementes e três dificuldades. Foram exercitados desvio, colisão e fuga, a travessia da ave e do veado com a bicicleta parada, a pausa durante a travessia e a posição da árvore entre ciclista e onça. Segurar o freio até parar com RPM alto também acionou a emboscada, após o aviso de dez segundos.

O teste do aplicativo macOS com rede bloqueada percorreu 1.024,0 m e 23 desafios em 1920 × 1080 no Apple M4. O controle percorreu quatro encontros de fauna, atingiu uma colmeia, despistou o enxame e escapou duas vezes da onça. A medição com captura de vídeo ficou em média em 57,5 FPS e em 17,5 ms no percentil 95. [Fuga da onça gravada no jogo](imagens/fuga-arvore.mp4)

A opção `-trilhaQuedas` da compilação de verificação exercita separadamente buraco, tronco, rochas, passarela, rampa, curva, perseguição da onça, emboscada em baixa velocidade, cobra, veado, arara e abelhas. O teste verifica onze corpos físicos, deslocamento do tronco do ciclista, encerramento da sequência, causa registrada e limpeza ao voltar ao menu. O relatório fica em `Builds/Verification/quedas-check.txt`.

## Árvore na aproximação e aviso de animais (v8)

Em 64,8 km de simulação, nove combinações de semente e dificuldade completaram 1.552 desafios. O teste confirmou a árvore na mesma posição antes e durante a queda, a pausa congelando a inclinação, a passagem ao acelerar e a colisão por chegada tardia. Conferiu ainda as quatro espécies, trechos sinalizados vazios e a possibilidade de repetir uma espécie em áreas consecutivas.

A partida offline percorreu 1.287,3 m em 1920 × 1080 no Apple M4, com 26 desafios, três fugas da onça e média de 59 FPS. O condutor passou pelas áreas vazias e pelos quatro tipos de fauna.

No player do Mac, a verificação das treze causas de perda incluiu o impacto contra a árvore com a bicicleta e o ciclista articulado. O percurso foi gravado à velocidade normal com a câmera acompanhando a bicicleta e o retrovisor ativo. [Gravação da aproximação e da fuga](imagens/arvore-na-aproximacao.mp4)

## Densidade do percurso e travessias sem placa

A simulação completou 64,8 km em três sementes e três dificuldades, com 1.662 desafios concluídos. Em 48 blocos por combinação, foram conferidos a quantidade de buracos e passarelas, a frequência das colmeias, o espaço livre para as travessias, a separação entre encontros e a reprodução de cada sorteio pela semente. O teste exercita as colisões de cobra, veado e arara entre as manobras e verifica a direção do impacto.

Nos primeiros 1.280 m do desafio de recorde, em Passeio, o gerador coloca oito setores de buracos, cinco passarelas e uma colmeia. A partida offline no Mac atravessou esses três encontros sem placa e completou 1.280,1 m com 29 desafios. O player registrou média de 59,2 FPS em 1920 × 1080 no Apple M4.

## Repetir no projeto

Com o Unity aberto em `Game/`, execute na raiz do repositório:

```sh
unity recompile --project-path ./Game
unity command --project-path ./Game script run --file Verification/RideChecks.cs --entry RideChecks.Main
unity command --project-path ./Game script run --file Verification/JaguarChecks.cs --entry JaguarChecks.Main
unity command --project-path ./Game script run --file Verification/UsbCheck.cs --entry UsbCheck.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 120
```

A verificação USB usa o Python 3 local para criar um par de terminais. Para repetir a medição de desempenho e a partida com conexões de saída bloqueadas:

```sh
sandbox-exec -p '(version 1)(allow default)(deny network-outbound)' \
  "Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" \
  -screen-width 1920 -screen-height 1080 -screen-fullscreen 1 \
  -logFile "$PWD/Builds/Verification/offline.log"
```

O player escreve o resultado em `Builds/Verification/player-check.txt` e as capturas de ambiente, manobra e perseguição na mesma pasta. O condutor automático só é incluído nessa compilação de verificação. Para reconstruir o aplicativo jogável use o comando de build do [ambiente local](local-development.md).

## Circuito Neon

O teste `Game/Verification/NeonChecks.cs` verifica a rampa contínua, o teto, o retorno a 55 RPM na sequência, a resposta musical ao sensor, a pontuação por tempo e proximidade da meta, as 24 grades e a persistência do ranking.

Com o Editor aberto, execute na raiz do repositório.

```sh
unity command --project-path ./Game script run --file Verification/NeonChecks.cs --entry NeonChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 150
sandbox-exec -p '(version 1)(allow default)(deny network-outbound)' \
  "Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -circuitoNeon \
  -screen-width 1440 -screen-height 900 -screen-fullscreen 0 \
  -logFile "$PWD/Builds/Verification/neon-player.log"
```

O player de verificação inicia pelo menu, ajusta a cadência pelo scroll, captura a partida e verifica o BPM reproduzido a 42 e 72 RPM, a parada e retomada da música, a pausa da partida, a repetição da faixa, o ranking e o retorno à floresta. Usa perfis temporários. O resultado fica em `Builds/Verification/neon-check.txt`. A latência da TV, das caixas de som e do sensor montado na bicicleta precisa ser conferida no equipamento físico.

### Piloto de notas

A opção `-notasNeon` do player de verificação abre **Circuito Neon → Jogar por notas** e percorre *Blue (Da Ba Dee)* inteira. O teste alterna Espaço e clique esquerdo, segura uma tecla durante uma nota, pausa e retoma a faixa e confere a posição do áudio e o placar salvo após a quinta falha. Exercita também as duas pedaladas livres, a primeira estrela e a retomada acelerada depois do descanso. A captura e o resultado ficam em `Builds/Verification/blue-notas.png` e `Builds/Verification/blue-notas.txt`. O teste de regras também injeta pacotes BIKE1 para conferir a primeira volta, a repetição de um pacote e a chegada de vários contatos juntos.

Para medir a sincronia do áudio, rode o player de verificação com `-sincroniaBlue /tmp/blue-audio` e execute `python3 Game/Verification/check_blue_sync.py /tmp/blue-audio` com FFmpeg, NumPy e SciPy disponíveis. O teste compara doze trechos captados do mixer com o MP3 original, incluindo retomadas a 125, 130 e 155 BPM. Aceita até 10 ms de desvio e exige correlação acima de 0,9.

### Orla do modo por notas

Em 11 de dezembro de 2026, o player de verificação no Apple M4 percorreu a primeira volta de *Blue* e iniciou a segunda a 130 BPM. A partida terminou com 137 acertos e 13.850 pontos. O teste verificou o ciclista articulado, o retorno à trilha e a restauração do céu. Em 1920 × 1080, 8.082 quadros ativos tiveram mediana de 16,7 ms e percentil 95 de 17,0 ms. Na conferência separada do mixer, o maior desvio absoluto entre os doze trechos e a gravação foi de 0,0 ms. [Captura da partida](imagens/orla-notas.jpg)

### Biblioteca de músicas

O teste de regras percorre um ciclo completo na meta e com desvios de cadência. Para verificar o player, prepare uma pasta temporária com um arquivo de cada formato (MP3, OGG Vorbis e WAV, nessa ordem alfabética). A verificação usa amostras de 4,55 s a 120 BPM com início configurado em 0,25 s. Depois de gerar o player de verificação, execute:

```sh
"Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -neonBiblioteca /caminho/para/amostras
```

A verificação copia os arquivos para um perfil temporário, ouve e marca o BPM, reabre a configuração salva e mede a posição de reprodução após mudanças de faixa, subidas e descidas de andamento. O relatório fica em `resultado.txt` na pasta das amostras.

### Perfis e trânsito da orla

A opção `-perfisLocais` do player de verificação percorre criação, edição, cancelamento e troca a partir do piloto. Confere os dois modelos durante a partida, relê o perfil do disco e verifica a atribuição dos resultados. O relatório é salvo em `perfis.txt` ao lado do aplicativo de verificação.

```sh
unity command --project-path ./Game script run --file Verification/OrlaChecks.cs --entry OrlaChecks.Main
```

O teste inspeciona as cinco carrocerias importadas, as quatro regiões de contato dos pneus e as pinturas alternativas. Simula uma hora de tráfego com cadência variável, inclusive a passagem pela emenda do circuito, e mede o movimento da pelve e dos pés dos dois personagens a 100 RPM.

### Estúdio de marcação

O player de verificação aceita `-estudio` e trabalha com um arquivo de perfis temporário. Exercita marcação em reprodução e pausa, trechos livres, desfazer/refazer, persistência, ensaio, oficialização, seleção entre faixas e importação de WAV. Gera `estudio.txt` e capturas da linha do tempo e da trilha.

Com `-sincroniaEstudio /caminho/para/capturas`, o player registra a saída do mixer depois de cinco reposicionamentos em *Blue*. Execute `python3 Game/Verification/check_studio_sync.py /caminho/para/capturas` com FFmpeg, NumPy e SciPy. O teste compara as amostras com o MP3 original a 50%, 75% e 100%, com tolerância de 10 ms e correlação mínima de 0,90.


## Provador de uniformes da versão 0.3.0

O teste de perfis no player macOS seleciona as quatro peças pelo controle, altera as cores, salva e relê o perfil do disco. Cancela uma segunda combinação e verifica que o outro perfil mantém o uniforme original. O teste de orla verifica as máscaras e os materiais de ambos os ciclistas nos modos de trilha, cadência e notas. O teste de migração abre um perfil anterior à personalização.

[Provador no jogo](imagens/escolha-ciclista.jpg) · [Rosto masculino na pose de pedalada](imagens/rosto-ciclista.jpg)

## Geometria facial da versão 0.3.1

A verificação `Game/Verification/FaceShape.cs` mede a posição dos vértices da região facial em relação ao crânio, aplicando as matrizes e os pesos de animação do Unity. Na bicicleta de estrada e na de cadência, 6.812 vértices foram acompanhados em 16 poses, com desvio máximo de 0,087 mm. O teste falha se o desvio ultrapassar 1 mm. O teste de perfis também abre o rosto no provador dentro do aplicativo para macOS. [Comparação no provador](imagens/comparacao-rosto.jpg)

## Rota Bruta

Em 11 de dezembro de 2026, o teste de regras percorreu 28.338 m em 153 confrontos. Para cada combinação de três dificuldades e ritmos confortáveis de 30, 60 e 100 ciclos/min, o teste completou as cinco fases e repetiu a última com a outra escolha. Foram 783 acertos e 193 bloqueios. O teste também cobriu pausa, ausência de pedalada, fuga do alvo, captura, perda da blindagem, retorno ao confronto, gravação dos finais e separação entre treino, campanha, ranking e perfis.

O player de verificação percorre a primeira fase com um controle virtual. Executa o menu pelo direcional e A, alinha a bike, aperta X, desvia dos buracos, abaixa na passarela, acompanha Vespa pelo retrovisor e usa o escudo. Confere o ponto de retorno no disco e a liberação da segunda fase. O teste USB usa uma porta serial virtual do macOS com mensagens BIKE1 de 65 RPM e injeta scroll durante a preparação para conferir que o treino não interfere. O hardware físico continua pendente de avaliação.

Com o Unity aberto, execute na raiz do projeto.

```sh
unity command --project-path ./Game script run --file Verification/AdventureChecks.cs --entry AdventureChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 180
"Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -rotaBruta -screen-width 1440 -screen-height 810 -screen-fullscreen 0 -logFile "$PWD/Builds/Verification/rota-treino.log"
python3 Game/Verification/AdventureUsb.py
```

Os relatórios ficam em `Builds/Verification/rota-treino.txt` e `Builds/Verification/rota-usb.txt`. O aplicativo jogável local fica em `Builds/RotaBruta/BikeIndoor.app`.

## Costa do Farol

O teste de regras simula nove corridas, com três ritmos por nível. Verifica direção proporcional, frenagem, perda de velocidade no acostamento, vácuo, contato entre bicicletas, chegada decidida dentro do mesmo passo de simulação e contagem de voltas. Também testa a pausa de todos os participantes, a distância através da linha de chegada, a classificação pelo menor tempo de cada perfil e os desbloqueios separados por entrada. A prova sem virar a 120 RPM termina fora do pódio.

O aplicativo de teste usa um perfil temporário e um controle virtual. Ele entra pelo menu, pilota com o analógico, pausa, retoma, termina o nível Estreante, verifica a gravação, inicia e abandona o nível Esporte e volta à trilha. Na variante USB, uma porta serial virtual transmite mensagens BIKE1 de 65 RPM. O teste injeta scroll e RT para conferir a exclusividade da bike. Interrompe o sinal por três segundos e confere se o cronômetro fica parado até a reconexão e a retomada. O controle e a bicicleta físicos ainda precisam ser avaliados.

Com o Editor aberto, execute na raiz do projeto.

```sh
unity command --project-path ./Game script run --file Verification/CoastChecks.cs --entry CoastChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 180
"Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -costaDoFarol -screen-width 1440 -screen-height 810 -screen-fullscreen 0 -logFile "$PWD/Builds/Verification/farol-sim.log"
python3 Game/Verification/CoastUsb.py
```

Os relatórios ficam em `Builds/Verification/farol-sim.txt` e `Builds/Verification/farol-usb.txt`. O aplicativo jogável local fica em `Builds/CostaDoFarol/BikeIndoor.app`.

## Elenco no Unity

Em 11 de dezembro de 2026, o Unity verificou os 64 pares de ciclista e bicicleta em 24 poses de uma volta completa do pedal. O maior desvio dos punhos e tornozelos em relação aos alvos foi de 0,0045 mm. O teste também confere a posição dos cubos, o giro da roda, o alinhamento dos pedivelas, os quatro grupos de roupa, a pintura e a presença de seis personagens distintos na corrida.

O aplicativo de verificação usa um perfil temporário e um controle virtual. Percorre os oito conjuntos, mistura peças, pinta o quadro, troca de bicicleta com a mesma ciclista, salva, cancela uma edição, relê o arquivo e compara os modelos na trilha, na largada do circuito, na queda e na orla. As imagens e o relatório ficam em `Builds/Verification/Elenco/`. O aplicativo para jogar fica em `Builds/Elenco/BikeIndoor.app`.

Com o projeto aberto no Unity, execute na raiz do repositório.

```sh
unity recompile --project-path ./Game
unity command --project-path ./Game script run --file Verification/ElencoChecks.cs --entry ElencoChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 180
"Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -perfisLocais -screen-width 1440 -screen-height 810 -screen-fullscreen 0 -logFile "$PWD/Builds/Verification/perfis-elenco.log"
```
