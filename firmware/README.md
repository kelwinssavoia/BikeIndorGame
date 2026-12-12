# Primeiro teste do sensor no ESP32

Teste de bancada para o sensor magnetico passivo ja verificado com multimetro. O objetivo e conferir montagem, envio de codigo e leitura pelo USB. Nao e o firmware definitivo de medicao da bike.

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

Ainda falta validar a captura na rotacao real da bike, ajustar o filtro, calibrar a relacao entre passagens e ritmo e integrar os dados ao jogo. A confirmacao de leitura nao substitui esses testes.

## Referencias

- [Instalacao oficial do Arduino ESP32](https://docs.espressif.com/projects/arduino-esp32/en/latest/installing.html).
- [GPIO e pull-up interno](https://docs.espressif.com/projects/arduino-esp32/en/latest/api/gpio.html).
- [Monitor Serial no Arduino IDE 2](https://docs.arduino.cc/software/ide-v2/tutorials/ide-v2-serial-monitor/).
