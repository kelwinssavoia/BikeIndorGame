# Hardware e arquitetura proposta

## Hardware confirmado na conversa

O sensor original foi testado com multímetro: sem ímã, circuito aberto; com ímã próximo, continuidade; ao afastar, circuito aberto novamente. Isso confirma um contato magnético utilizável. O componente interno exato não foi aberto ou identificado por modelo.

O usuário comprou ESP32 WROOM DevKit de 38 pinos com USB-C e kit de protoboard de 400 pontos com jumpers macho-macho e macho-fêmea. Possui cabos USB-C. A estratégia escolhida é cortar o plugue original e soldar cada condutor a um jumper, isolando as emendas individualmente; ferro de solda, estanho e material de isolamento precisam estar disponíveis na montagem. Não será comprado um novo sensor ou borne para essa montagem.

```text
Ímã em peça giratória → sensor → dois fios → ESP32
                                         ↓ USB de dados
Controle → computador executando Unity → televisão
```

Para o contato passivo isolado, ligar um condutor ao GND e outro a uma entrada digital com pull-up interno; a ordem dos dois fios não importa. Conferir o pinout da placa recebida e escolher uma entrada com pull-up disponível. As entradas do ESP32 usam lógica de 3,3 V. O conector USB-C da placa não transforma o sensor em um dispositivo USB direto.

O WROOM DevKit normalmente usa uma ponte USB para serial; não pressupor USB nativo ou capacidade de aparecer como controle HID. Será necessário programar o ESP32 e validar cabo de dados, driver e porta no computador. [Guia oficial de uma placa ESP32 DevKitC de referência](https://docs.espressif.com/projects/esp-dev-kits/en/latest/esp32/esp32-devkitc/user_guide.html).

## Firmware proposto

- Detectar apenas uma transição por passagem do ímã, não contar repetidamente enquanto o contato permanecer fechado.
- Tratar repiques do contato com filtro ajustado à maior rotação esperada.
- Manter contador de eventos e tempo entre passagens no próprio ESP32.
- Enviar estado e eventos por serial sem bloquear a contagem.
- Informar parada de rotação e manter sinal de comunicação, permitindo distinguir parada de desconexão.

A instalação atual foi conferida pelo usuário em uma passagem por volta completa do pedal. O firmware do jogo usa filtro de 25 ms entre bordas e envio a cada 100 ms. Alterar a posição do sensor ou do ímã exige conferir a calibração novamente. Um único ímã não revela sentido de rotação nem mede resistência ou potência.

## Comunicação proposta

O protocolo BIKE1 usa mensagens por linha com tempo do dispositivo, contador de pulsos, intervalo medido e estado de movimento. O parser tolera mensagens parciais e descarta linhas inválidas ou de outra versão. Formato e unidades estão descritos na implementação abaixo.

Usar a medição do dispositivo evita confundir atraso no recebimento USB com mudança de ritmo. Reinício do ESP32, retorno do contador e reconexão precisam reinicializar a leitura sem criar picos falsos de velocidade.

A integração atual usa um leitor nativo macOS, exercitado com porta serial virtual. O teste com a placa física no jogo ainda está pendente. A entrada simulada continua disponível para desenvolver e verificar as regras sem hardware.

## Implementação do MVP no macOS

O sketch `hardware/BikeSensor/BikeSensor.ino` usa o GPIO27 com pull-up e interrupção na borda de descida. Na placa recebida, o pino está marcado D27. O filtro entre bordas é de 25 ms. O ESP32 envia uma linha a cada 100 ms em 115200 baud, 8N1. O intervalo usa o relógio do dispositivo. A instalação foi calibrada pelo usuário em uma passagem por volta completa do pedal.

```text
BIKE1,tempo_ms,contador,intervalo_us,movendo
BIKE1,12300,15,1000000,1
```

`movendo` vale 0 ou 1. Com o contato parado, as mensagens continuam. O firmware indica parada após duas vezes o último período, limitado entre 1,5 e 8 segundos, e envia intervalo zero quando parado. Na retomada, a primeira passagem estabelece uma nova referência; a segunda permite medir o ritmo sem incluir o tempo de espera. A suavização da cadência fica no Unity.

O leitor descarta linhas malformadas e duplicadas, exige um pulso novo ao conectar e limpa a leitura no reinício do dispositivo. Após 1,2 s sem uma mensagem válida de uma conexão estabelecida, o jogo pausa a tentativa. A reconexão permite preparar a retomada. Fechar o Monitor Serial do Arduino antes de abrir o jogo para liberar a porta.

Em **Configurar trilha**, escolha **Sensor USB**, configure **Pulsos por ciclo: 1** para a instalação já testada e ajuste o ritmo confortável a partir do indicador. O leitor procura portas USB, WCH e SLAB em `/dev/cu.*`. Para selecionar uma porta específica entre vários dispositivos, feche o aplicativo e use `open Builds/BikeIndoor.app --args -bike-port /dev/cu.NOME_DA_PORTA`.

A versão anterior do sketch compilou com Arduino-ESP32 2.0.17 para `esp32:esp32:esp32`. A atualização de parada/retomada foi compilada e executada com um adaptador Arduino no computador, e 36 mensagens produzidas pelo sketch passaram pelo parser real do Unity. A compilação desta atualização para o ESP32 e o teste físico dentro do jogo ainda dependem de carregar a placa. O [guia do firmware](../hardware/BikeSensor/README.md) contém os passos e comandos de verificação.

O fonte do transporte é `hardware/bike_serial.c`. Para reconstruir a biblioteca universal no Mac:

```sh
clang -arch arm64 -arch x86_64 -dynamiclib -O2 hardware/bike_serial.c \
  -o Game/Assets/Trilha/Plugins/macOS/libBikeSerial.dylib
```

## Separação dos sistemas

| Sistema | Responsabilidade |
| --- | --- |
| Entrada de pedalada | Entregar ritmo calibrado, estado da conexão e origem real ou simulada |
| Entrada de ações | Entregar faixa, salto, agachamento, freio e pausa |
| Movimento | Converter entradas em avanço, frenagem, troca de faixa e trajetória de salto |
| Percurso | Definir posição longitudinal e lateral, trecho, regras e oportunidades de reação |
| Sessão | Coordenar preparação, jogo, pausa, recuperação e resultado |
| Dificuldade | Evoluir parâmetros pela distância ativa e respeitar tetos |
| Animação e câmera | Representar o estado do jogo e manter os obstáculos legíveis |
| Perfis e resultados | Preservar configurações, histórico e categorias de ranking local |

A lógica de percurso e pontuação deve continuar separada da porta serial, dos botões específicos do controle e de fornecedores de modelos.

## Estados da sessão

Seleção de perfil, preparação, em jogo, pausado, em recuperação e resultado. Salto e frenagem são situações do movimento, não substitutos da sessão inteira. Mudanças de estado devem ter regras explícitas para temporizadores, pontuação e leitura da entrada.

Perda de conexão do sensor pausa a tentativa e informa o motivo; não manter indefinidamente a última velocidade recebida. Parar de pedalar com conexão ativa aciona as regras normais do trecho. A reconexão passa por preparação antes de devolver controle.

## Persistência offline

Salvar perfis, preferências, calibração e resultados em arquivos locais com versão de esquema e escrita atômica ou recuperação equivalente. Registrar semente, versão de geração, dificuldade, assistências, calibração, origem da entrada, distância, tempo ativo, pausas e motivo de fim.

O ranking é uma classificação de registros locais; não exige servidor ou autenticação. O build deve carregar modelos, texturas, áudio e animações empacotados, sem depender de URLs externas ou de serviços de IA durante a sessão.

## Verificação antes de fechar o hardware

A leitura na bike foi confirmada no teste de bancada, incluindo amostras próximas de 37 e 134 RPM. Antes de testar no jogo, revisar o isolamento das emendas, manter o contato original desconectado do mostrador antigo e carregar o firmware BIKE1. Conferir no jogo a calibração de um pulso por volta, a resposta em movimento, a parada e a retomada.
