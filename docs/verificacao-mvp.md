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

O Circuito Neon usa apenas a gravação de *Blue (Da Ba Dee)*. As outras gravações e o catálogo original ficam em [art/source-assets/neon](../art/source-assets/neon), fora do aplicativo. As partidas de versões anteriores continuam no histórico.

Com o Editor aberto, execute na raiz do repositório.

```sh
unity command --project-path ./Game script run --file Verification/NeonChecks.cs --entry NeonChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 150
for teste in controleMenu notasNeon ritmoMedio; do
  "Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" "-$teste" \
    -screen-width 1440 -screen-height 810 -screen-fullscreen 0 \
    -logFile "$PWD/Builds/Verification/$teste.log"
done
```

O player usa perfis temporários. A opção `-controleMenu` usa o direcional e o analógico virtuais para conferir a ordem dos botões do Neon, o ajuste de sincronia, o retorno dos perfis, a pausa e a saída de uma partida por notas. Também testa a navegação em Configurar trilha, Comandos e Histórico. O log registra `PASS menu` ao concluir.

### Blue no Circuito Neon

A gravação local `01-blue-da-ba-dee.mp3` é a edição Dance Fruits de *Blue (Da Ba Dee)*, 48 kHz. O [mapa](../Game/Assets/Trilha/Resources/Neon/BlueNotes.json) define 125 BPM, 68 compassos de 0,0685 s a 130,6285 s e as notas em milissegundos da gravação decodificada. O player compensa os 47 ms da importação antes da reprodução. O ajuste individual de sincronia das notas continua no perfil.

| Multiplicador | Andamento | Notas | Menor intervalo real |
| --- | --- | --- | --- |
| 1× | 125 BPM | 147 | 476 ms |
| 2× | 130 BPM | 151 | 458 ms |
| 3× | 135 BPM | 155 | 441 ms |
| 4× | 140 BPM | 159 | 425 ms |
| 5× | 145 BPM | 163 | 410 ms |
| 6× | 150 BPM | 167 | 397 ms |
| 7× | 155 BPM | 171 | 384 ms |

No modo por notas, os trechos livres da gravação vão de 19,269 a 26,949 s e de 82,629 a 90,309 s. Os dois cortes antes da volta do grave ficam sem notas. Os sprints retomam no bumbo, perto de 36,552 e 99,912 s. A verificação de regras compara as notas com ataques medidos no MP3 e com a grade de 480 ms. As janelas de ±160 ms continuam separadas mesmo a 155 BPM.

No ritmo médio, `rpm` define o centro da faixa no primeiro tempo do compasso indicado por `bar`. A meta varia de forma linear entre os pontos e fica dentro de 55–80 RPM em *Blue*. A margem é de 5 RPM para cada lado. A média usa até 80 amostras a 20 Hz, com o relógio de reprodução parado na pausa e uma janela nova a cada repetição.

O teste `Game/Verification/NeonChecks.cs` confirma que só *Blue* está no pacote e recupera os recordes dos dois modos de um perfil de teste. Percorre oito repetições de cada modo e verifica os limites de RPM, a saída e a recuperação da faixa, o piso de zero, o multiplicador e o descanso. Compara também as pontuações a 30 e 144 quadros por segundo e injeta pacotes BIKE1 para verificar pulsos individuais, repetidos e em lote.

- `-notasNeon` abre **Jogar por notas**, alterna Espaço e clique esquerdo, segura uma tecla durante uma nota, pausa e retoma a música, passa pelos dois trechos livres e inicia a segunda repetição a 130 BPM. Deixa sete notas passarem, retoma com 2× e confere o resultado salvo manualmente. O relatório e a captura ficam em `Builds/Verification/blue-notas.txt` e `blue-notas.png`.
- `-ritmoMedio` entra pelo botão **Ritmo médio**, simula um atraso de 1,2 s na contagem inicial e confere que o jogo continua sem computar amostras antes da primeira batida. Depois, simula 55, 100 e 60 RPM pelo scroll e verifica a média móvel, os dois sentidos da pontuação, a pausa, o áudio, o reinício e a separação dos rankings. Gera `ritmo-medio.txt`, `ritmo-medio.png` e `ritmo-acima.png` na pasta de verificação.

Para medir a sincronia do áudio, rode o player de verificação com `-sincroniaBlue /tmp/blue-audio` e execute `python3 Game/Verification/check_blue_sync.py /tmp/blue-audio` com FFmpeg, NumPy e SciPy disponíveis. O teste compara doze trechos captados do mixer com o MP3 original, incluindo retomadas a 125, 130 e 155 BPM. Aceita até 10 ms de desvio e exige correlação acima de 0,9.

### Orla do modo por notas

Em 15 de dezembro de 2026, o teste por notas em 1280 × 720 completou a primeira volta e entrou na segunda com o multiplicador 2×. Registrou 148 acertos e 15.050 pontos, com 8.288 quadros ativos, mediana de 16,7 ms e percentil 95 de 17,1 ms. As doze comparações entre o mixer e a gravação original tiveram desvio absoluto inferior a 0,1 ms e correlação mínima de 0,994. Esses valores medem a reprodução interna. A latência das caixas, do monitor e do sensor físico continua dependendo do equipamento.

O teste de ritmo médio manteve a média ao pausar e recuperou pontos depois de voltar à faixa. O teste USB usou uma porta serial virtual do macOS. A compilação de uso normal em `Builds/CircuitoNeon/BikeIndoor.app` passou sem avisos ou erros e a assinatura local passou pela verificação estrita. [Partida por notas](imagens/blue-notas.png) · [Ritmo médio](imagens/ritmo-medio.png)

Em 11 de dezembro de 2026, o player de verificação no Apple M4 percorreu a primeira volta de *Blue* e iniciou a segunda a 130 BPM. A partida terminou com 137 acertos e 13.850 pontos. O teste verificou o ciclista articulado, o retorno à trilha e a restauração do céu. Em 1920 × 1080, 8.082 quadros ativos tiveram mediana de 16,7 ms e percentil 95 de 17,0 ms. Na conferência separada do mixer, o maior desvio absoluto entre os doze trechos e a gravação foi de 0,0 ms. [Captura da partida](imagens/orla-notas.jpg)

### Perfis e trânsito da orla

A opção `-perfisLocais` do player de verificação percorre criação, edição, cancelamento e troca a partir do Circuito Neon. Confere os dois modelos durante a partida, relê o perfil do disco e verifica a atribuição dos resultados. O relatório é salvo em `perfis.txt` ao lado do aplicativo de verificação.

```sh
unity command --project-path ./Game script run --file Verification/OrlaChecks.cs --entry OrlaChecks.Main
```

O teste inspeciona as cinco carrocerias importadas, as quatro regiões de contato dos pneus e as pinturas alternativas. Simula uma hora de tráfego com cadência variável, inclusive a passagem pela emenda do circuito, e mede o movimento da pelve e dos pés dos dois personagens a 100 RPM.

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

O teste de regras simula três ritmos em cada um dos cinco níveis. Verifica direção proporcional, frenagem, perda de velocidade no acostamento, vácuo, contato entre bicicletas, chegada decidida dentro do mesmo passo de simulação e contagem de voltas. Também testa a pausa de todos os participantes, a distância através da linha de chegada, a classificação pelo menor tempo de cada perfil e a separação por entrada e versão das regras.

Nas regras v2, os cinco rivais completaram as provas com a bike do jogador parada na largada. O teste no Unity mede a cadência dos rivais enquanto correm e divide o tempo do vencedor pelo número de voltas.

| Nível | Média dos rivais | Tempo médio do líder por volta |
| --- | ---: | ---: |
| Fácil | 60,5 RPM | 84,90 s |
| Médio | 78,2 RPM | 68,25 s |
| Difícil | 93,9 RPM | 57,11 s |
| Elite | 105,8 RPM | 51,13 s |
| Expert | 119,3 RPM | 47,83 s |

Em outro teste, o jogador esperou o líder completar uma volta e então correu a 200 RPM, buscando o lado interno das curvas. Terminou em 6º nas quatro provas de múltiplas voltas. Largando junto com o grupo no Expert, a simulação a 120 RPM pelo centro chegou em 6º e a de 133 RPM por dentro venceu.

O aplicativo de teste usa um perfil temporário e um controle virtual. Ele entra direto no Expert, volta ao Fácil, pilota com o analógico, pausa, retoma, verifica a gravação da chegada, inicia e abandona o Médio e volta à trilha. Na variante USB, uma porta serial virtual transmite mensagens BIKE1 de 65 RPM. O teste injeta scroll e RT para conferir a exclusividade da bike. Interrompe o sinal por três segundos e confere se o cronômetro fica parado até a reconexão e a retomada. O controle e a bicicleta físicos ainda precisam ser avaliados.

Com o Editor aberto, execute na raiz do projeto.

```sh
unity command --project-path ./Game script run --file Verification/CoastChecks.cs --entry CoastChecks.Main
unity command --project-path ./Game script run --file Verification/BuildPlayerCheck.cs --entry BuildPlayerCheck.Main --timeout 180
"Builds/Verification/TrailCheck.app/Contents/MacOS/Trilha Indoor" -costaDoFarol -screen-width 1440 -screen-height 810 -screen-fullscreen 0 -logFile "$PWD/Builds/Verification/farol-sim.log"
python3 Game/Verification/CoastUsb.py
```

Os relatórios ficam em `Builds/Verification/farol-sim.txt` e `Builds/Verification/farol-usb.txt`. O aplicativo jogável local fica em `Builds/CostaDoFarolExpert/BikeIndoor.app`.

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

## História · BREU

Em 11 de dezembro de 2026, o teste de regras concluiu 180 travessias. Ele combina 15 estradas, duas variantes, os dois sentidos e ritmos de 30, 60 e 100 ciclos por minuto. Também verifica a posição dos destinos, o efeito da reserva, o encerramento do prazo, a opção de tempo adicional e a retomada do progresso.

O aplicativo de teste usa um perfil temporário, controle virtual e simulação acelerada para percorrer a história. Verifica os menus, as pausas, a retomada, a investigação, a expedição livre e o retorno à trilha. A interface foi verificada em 1440 × 810. As capturas e os relatórios em `Builds/Tempestade/qa/` podem revelar a história.

O ensaio de USB transmite pacotes BIKE1 de 65 ciclos por minuto por uma porta serial virtual do macOS. Interrompe a transmissão por três segundos e verifica a suspensão do relógio e a retomada. A leitura do sensor físico e a calibração na bicicleta ainda precisam ser verificadas com o equipamento conectado.

Com o projeto aberto no Unity, execute na raiz do repositório.

```sh
unity command --project-path ./Game script run --file Verification/BreuChecks.cs --entry BreuChecks.Main --timeout 120
unity command --project-path ./Game script run --file Verification/BuildBreuCheck.cs --entry BuildBreuCheck.Main --timeout 240
QA="$PWD/Builds/Tempestade/qa"
"$QA/BreuCheck.app/Contents/MacOS/Trilha Indoor" -breu -screen-width 1440 -screen-height 810 -screen-fullscreen 0 -logFile "$QA/check.log"
python3 Game/Verification/BreuUsb.py
cat "$QA/breu-check.txt" "$QA/breu-usb.txt"
```

O aplicativo para jogar fica em `Builds/Tempestade/BikeIndoor.app`. O pacote local `Builds/Tempestade/BikeIndoor-BREU-macOS-arm64.dmg` contém o mesmo aplicativo e um atalho para Aplicativos.
