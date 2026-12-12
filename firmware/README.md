# Primeiro teste do sensor no ESP32

Teste de bancada para o sensor magnetico passivo ja verificado com multimetro. O objetivo e conferir montagem, envio de codigo e leitura pelo USB. Nao e o firmware definitivo de medicao da bike.

Para testar no jogo, usar **[BikeSensor.ino](../hardware/BikeSensor/BikeSensor.ino)** e seguir o [guia de integracao USB](../hardware/BikeSensor/README.md). O jogo espera mensagens BIKE1, nao as linhas de diagnostico deste teste.

## Ligacao

Fazer toda a montagem sem o cabo USB conectado e com o sensor desconectado do mostrador original. O circuito usa somente GPIO27 e GND; o pull-up e interno. Nao conectar o sensor aos pinos 5V, VIN ou 3V3.

O ESP32 pode ficar fora da protoboard, usando jumpers macho-femea. Essa montagem evita problemas de largura de algumas placas de 38 pinos.

| Ligacao | Ponto na protoboard |
| --- | --- |
| Jumper do pino marcado D27, 27 ou IO27 no ESP32 | A10 |
| Um condutor do sensor | B10 |
| Jumper de qualquer pino marcado GND no ESP32 | A12 |
| Outro condutor do sensor | B12 |

Os cinco furos A a E de um mesmo numero sao conectados entre si na protoboard padrao. O grupo F a J e separado pelo canal central. Assim, A10 se conecta a B10, mas nao a A12. Nao e necessario usar os trilhos laterais de alimentacao. Os pontos indicados sao exemplos, nao numeros de pinos do ESP32.

Usar pontas macho para entrar na protoboard. Se os condutores do sensor terminarem em jumpers femea, intercalar jumpers macho-macho. As duas emendas de solda devem ficar isoladas uma da outra. O contato passivo nao tem polaridade.

Identificar o GPIO27 pela escrita da placa, nao contando o vigesimo setimo pino. Este teste se destina ao ESP32 WROOM classico comprado; se a placa recebida tiver outra identificacao, confirmar seu pinout antes de energizar.

## Programa no computador

1. Instalar [Arduino IDE 2](https://www.arduino.cc/en/software/) para o sistema e processador do computador.
2. Em Preferences ou Configuracoes, adicionar a URL oficial abaixo ao campo de URLs adicionais do Gerenciador de Placas.

```text
https://espressif.github.io/arduino-esp32/package_esp32_index.json
```

3. Abrir Boards Manager ou Gerenciador de Placas, buscar esp32 e instalar esp32 by Espressif Systems.
4. Selecionar ESP32 Dev Module para o WROOM classico, conforme a identificacao efetiva da placa recebida.
5. Conectar a placa por um cabo USB de dados e selecionar a porta que aparece. No macOS, o nome normalmente comeca com /dev/cu. e varia com a ponte USB serial.
6. Abrir `SensorBikeTest/SensorBikeTest.ino` e clicar em Upload ou Carregar.
7. Abrir Serial Monitor ou Monitor Serial e selecionar 115200 baud.

Se o envio parar em Connecting, manter BOOT pressionado enquanto tenta conectar e soltar quando a gravacao comecar. Se a porta nao aparecer, conferir cabo de dados e outra porta USB antes de investigar o driver especifico da ponte da placa. Nao instalar drivers de fabricantes aleatorios.

## Resultado esperado

```text
CONTATO=ABERTO PASSAGENS=0
PASSAGEM 1 TEMPO_MS=2500 INTERVALO_MS=NA
CONTATO=FECHADO PASSAGENS=1
CONTATO=ABERTO PASSAGENS=1
PASSAGEM 2 TEMPO_MS=3500 INTERVALO_MS=1000
CONTATO=FECHADO PASSAGENS=2
```

Aproximar e afastar o ima devagar. Cada aproximacao depois de afastar soma uma passagem. Manter o ima perto nao deve fazer a contagem aumentar continuamente. O estado tambem e publicado a cada segundo. O contador reinicia quando a placa reinicia; um ima ja proximo ao ligar nao conta uma nova passagem ate afastar e aproximar.

`TEMPO_MS` e o tempo desde que a placa iniciou; `INTERVALO_MS` e o tempo entre as duas ultimas passagens aceitas pelo filtro. Na primeira passagem aparece `NA`, pois ainda nao existe um intervalo anterior. Os tempos acima sao exemplos. 1000 ms equivalem a 1 segundo. Uma passagem so corresponde a uma volta completa da peca quando houver um ima por volta; a relacao com o pedal depende da instalacao.

O sketch foi atualizado para exibir esses tempos. Para usar a alteracao, reabrir o arquivo atualizado no Arduino IDE e carregar novamente na placa; editar o arquivo no computador nao reprograma o ESP32 automaticamente.

O filtro exige 10 ms de estabilidade. Esse valor serve ao teste manual; passagens muito rapidas podem ser ignoradas. Ajustar captura e filtro na versao definitiva conforme a posicao do sensor e a rotacao real. Nao interpretar esta contagem como voltas do pedal antes de conhecer a montagem.

## Validacao atual

Em 11 de dezembro de 2026, o usuario confirmou que a montagem e a leitura do sensor funcionaram. Na placa recebida, a entrada usada esta marcada como D27, correspondente ao GPIO27. O primeiro teste de leitura no computador foi concluido conforme o relato do usuario.

## Calibracao na bike

No teste instalado na bike, o usuario confirmou que as passagens seguintes ao inicio correspondiam a voltas completas do pedal. Para esta instalacao, adotar inicialmente **1 passagem por volta do pedal**. Se o sensor ou o ima mudar de posicao, conferir essa relacao novamente.

O intervalo de 6912 ms antes da passagem 12 foi explicado pelo usuario como espera para iniciar o teste e fica fora da media. Entre as passagens 12 e 23 houve 11 intervalos, totalizando 17698 ms, com media de 1608,91 ms por volta: aproximadamente **37,29 RPM**. Os intervalos individuais variaram de 1533 a 1736 ms.

Conversao para esta instalacao: `RPM = 60000 / INTERVALO_MS`. A leitura indica cadencia de pedalada, nao potencia ou resistencia da bike. O firmware definitivo precisa detectar parada em vez de manter indefinidamente a ultima RPM.

### Segundo teste em ritmo mais rapido

O segundo log fornecido pelo usuario passou de 38 para 48, registrando dez novas passagens. Excluindo o intervalo de 37655 ms que antecedeu a primeira passagem do novo trecho, entre as passagens 39 e 48 houve nove intervalos: 510, 447, 440, 426, 433, 435, 427, 435 e 475 ms. Total de 4028 ms e media de 447,56 ms por volta, equivalente a aproximadamente **134,06 RPM** para a relacao calibrada de uma passagem por volta do pedal.

Os intervalos de movimento ficaram entre 426 e 510 ms, sem uma duplicacao evidente do periodo nesse trecho. O aumento de dez passagens e consistente com o teste solicitado de dez voltas, mas o log isolado nao comprova a contagem fisica nem ausencia de perdas em toda velocidade. Trata-se de uma amostra curta, nao de um limite maximo validado.

O firmware integrado em `hardware/BikeSensor/BikeSensor.ino` foi preparado com deteccao de parada e retomada sem incluir o tempo de descanso no periodo. A suavizacao da RPM ja existe no leitor do jogo. O sketch passou por simulacao nativa e suas mensagens foram aceitas pelo parser real do Unity, reproduzindo os dois ritmos observados. Ainda e necessario carrega-lo no ESP32 e conferir funcionamento no jogo em uma pedalada continua mais longa, incluindo desaceleracao, parada e retomada.

## Referencias

- [Instalacao oficial do Arduino ESP32](https://docs.espressif.com/projects/arduino-esp32/en/latest/installing.html).
- [GPIO e pull-up interno](https://docs.espressif.com/projects/arduino-esp32/en/latest/api/gpio.html).
- [Monitor Serial no Arduino IDE 2](https://docs.arduino.cc/software/ide-v2/tutorials/ide-v2-serial-monitor/).
