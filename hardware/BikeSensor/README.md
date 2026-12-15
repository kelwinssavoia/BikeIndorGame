# Sensor para testar no jogo

Abra **BikeSensor.ino**, desta pasta, no Arduino IDE. Este e o firmware compativel com o leitor USB do jogo; o SensorBikeTest continua disponivel apenas para diagnostico no Monitor Serial.

## Enviar para a placa

1. Mantenha a montagem que ja funcionou: sensor entre **D27/GPIO27 e GND**.
2. Feche o jogo e escolha **ESP32 Dev Module**, a porta da placa e cabo USB de dados no Arduino IDE.
3. Abra `BikeSensor.ino` e clique em **Carregar**. Se parar em Connecting, mantenha BOOT pressionado ate comecar a gravacao.
4. Opcionalmente, confira algumas mensagens no Monitor Serial a **115200 baud**.
5. **Feche o Monitor Serial e o Plotter Serial antes de abrir o jogo.** Apenas um aplicativo deve usar essa porta por vez.

O circuito nao precisa mudar. Nao ligar o sensor a 5V, VIN ou 3V3. Fechar o Monitor Serial nao apaga o programa; a placa continua enviando enquanto estiver alimentada.

## Configurar no jogo

No aplicativo macOS, abra **Configurar trilha** e escolha:

- **Pedalada: Sensor USB**.
- **Pulsos por ciclo: 1**, conforme a instalacao testada de uma passagem por volta do pedal.
- **Ritmo confortavel:** escolha o ritmo que quer usar como referencia para jogar; os testes de 37 e 134 RPM nao definem automaticamente esse ajuste.

Pedale pelo menos duas voltas. A primeira passagem serve de referencia e a segunda permite calcular o ritmo. O indicador deve mostrar **Sensor conectado** e a cadencia atual. Inicie uma tentativa quando a leitura estiver respondendo.

O leitor atual procura automaticamente portas USB/WCH/SLAB do macOS. Para escolher uma porta especifica, feche o jogo e execute, da raiz do repositorio:

```sh
ls /dev/cu.*
open Builds/BikeIndoor.app --args -bike-port /dev/cu.NOME_DA_PORTA
```

Substitua o nome pelo dispositivo que aparece ao conectar o ESP32. O suporte USB existente nesta versao do jogo e para macOS; outros sistemas precisam de transporte correspondente.

## Mensagens esperadas

```text
BIKE1,100,0,0,0
BIKE1,2000,1,0,0
BIKE1,3000,2,1000000,1
BIKE1,5200,2,0,0
```

Formato: `BIKE1,tempo_ms,passagens,intervalo_us,movendo`.

O tempo inicial usa milissegundos. **O intervalo usa microssegundos:** 1000000 us = 1000 ms = 1 segundo = 60 RPM nesta instalacao. O ultimo campo indica movimento, 0 ou 1. O contador avanca uma vez por passagem aceita, mesmo quando ainda nao existe intervalo para calcular o ritmo.

O ESP32 envia uma mensagem a cada 100 ms, mesmo parado. Preserve o formato BIKE1 para o Unity interpretar a leitura.

## Leituras duplas

O jogo atualizado ja filtra pulsos extras com o firmware BIKE1 anterior. Com **1 pulso por ciclo**, uma volta precisa durar pelo menos **300 ms** para respeitar o teto de 200 RPM. O jogo ajusta esse tempo conforme a calibracao do perfil. Uma volta de 1 segundo dividida em 80 e 920 ms continua valendo 60 RPM.

Para filtrar tambem na placa, carregue o sketch atualizado. O ESP32 ignora novos contatos durante um terco do ultimo intervalo valido, com minimo de 37,5 ms e maximo de 300 ms. Esse filtro preserva a referencia da volta seguinte e funciona sem mudar o circuito.

## Parada e retomada

Sem uma nova passagem por duas vezes o ultimo periodo, o firmware indica parada. O tempo de espera fica entre **1,5 e 8 segundos**. Portanto, a RPM nao zera instantaneamente ao parar: a placa precisa distinguir uma pedalada lenta de uma parada.

Ao retomar, a primeira passagem nao usa o tempo de descanso como periodo. A segunda volta fornece o novo ritmo. O jogo continua recebendo mensagens de estado durante a espera, distinguindo bike parada de cabo desconectado.

## Teste fisico no jogo

1. Pedale em ritmo constante por dez voltas e confira se o indicador permanece estavel, sem picos de RPM.
2. Acelere e confira a resposta do indicador e do personagem.
3. Pare e aguarde o prazo de deteccao; o indicador deve voltar a zero.
4. Retome: a leitura deve reaparecer apos duas passagens, sem incluir o tempo parado.
5. Durante uma tentativa, desconecte o USB: o jogo deve reconhecer perda de comunicacao e pausar. Reconecte e prepare a retomada.

Se ficar aguardando sensor, confira primeiro se o upload foi feito com este arquivo, se o Monitor Serial esta fechado, se o cabo e de dados e se foi selecionada a porta correta.

## Verificacao automatizada

O teste nativo executa o sketch real com um adaptador de Arduino no computador e reproduz os intervalos medidos na bike, repiques, parada/retomada, retorno do relogio e falta de espaco na UART:

```sh
mkdir -p Builds/Verification
clang++ -std=c++17 -Wall -Wextra -Werror -I hardware/verification \
  hardware/verification/SensorChecks.cpp -o /tmp/bike-sensor-checks
/tmp/bike-sensor-checks Builds/Verification/sensor-firmware-trace.tsv
unity command --project-path ./Game script run \
  --file Verification/SensorFirmwareChecks.cs --entry SensorFirmwareChecks.Main
```

O segundo teste entrega os pacotes emitidos pelo firmware ao leitor real do Unity. Essas verificacoes nao substituem compilacao para o ESP32, upload e teste na placa fisica.
