# Escopo e entrega do MVP

## Objetivo

Validar se pedalar para avançar, enquanto se usa um controle para superar uma trilha dinâmica, é divertido e compreensível. Entregar uma primeira versão offline jogável, com identidade próxima do concept art, integração com o sensor e competição local.

## Escopo incluído

- Um bioma de floresta low poly, um ciclista base e uma bicicleta funcionalmente animada.
- Trilha infinita com três faixas, curvas automáticas e variação de relevo.
- Buracos, troncos para salto manual, galhos para abaixar, rampa com vão e curva que exige frear.
- Entrada por sensor USB, simulação de pedalada, teclado e controle tipo Xbox.
- Progressão por distância, metas e velocidades limitadas por tetos.
- Aviso de 10 segundos, pausas, recuperação e retomada preparada.
- Perfis locais, configuração de calibração, histórico, recorde pessoal e ranking local.
- Desafio reproduzível para recordes e trilha livre com semente registrada, compartilhando o mesmo gerador.
- HUD legível na TV, sons essenciais, menu e tela de resultado.
- Salvamento persistente inteiramente local e execução sem internet.

## Fora do escopo

História, exploração livre, missões, combate, economia, loja, base, melhorias de equipamento, vários biomas, multiplayer, ranking online, autenticação, fantasma de recorde, Bluetooth/Wi-Fi e medição de potência ou calorias. Serviços online para obter ou produzir assets são ferramentas de desenvolvimento; o jogo entregue continua offline.

## Etapas

### 1 Base técnica

Criar o projeto Unity com versão e pacotes fixados. Proposta: Unity 6 LTS, URP, C#, Input System, Cinemachine, Splines e Animation Rigging, usando versões compatíveis entre si. Identificar computador alvo e controle. Configurar a entrada simulada antes de depender do hardware.

Entrega: cena executável com navegação de menus, controle reconhecido e visualização do ritmo simulado.

### 2 Trecho curto completo

Construir um trecho de apresentação com curva, duas faixas bloqueadas por buracos, tronco, galho baixo e rampa. Usar geometria simples para testar dimensões antes de produzir acabamento. Integrar bicicleta, personagem e câmera.

Entrega: sequência finita que permite experimentar todas as ações, com espaços de reação e pouso ajustáveis. Primeiro teste do ciclista adaptado aos pedais e guidão.

### 3 Regras de ritmo e descanso

Implementar meta, teto, tolerância, exceções por trecho, recuperação e preparação de retomada. Testar a situação em que a meta pede aceleração e uma curva se aproxima. Separar falta de pedalada de falha de comunicação.

Entrega: a mesma sequência finita com regras coerentes e avisos legíveis.

### 4 Percurso infinito

Transformar os trechos validados em biblioteca reutilizável. Compor sequências reproduzíveis, validar soluções e reciclar objetos. Introduzir dificuldade progressiva limitada, caminho seguro e variação visual.

Entrega: tentativa sem fim pré-definido, encerrada pelas regras do jogo, sem crescimento contínuo de memória.

### 5 Hardware real

Com o ESP32 disponível, validar montagem e pulsos, programar firmware, integrar USB e calibrar na ergométrica. Comparar resposta real com a simulada, inclusive pedalada lenta, parada, desconexão e reconexão.

Entrega: build de teste controlada pela bike e pelo controle simultaneamente. A ausência temporária do hardware não bloqueia as etapas anteriores.

### 6 Perfis e recordes

Implementar criação e seleção de perfis, histórico, resultados e ranking local. Registrar versão, semente e configurações de cada tentativa. Separar entrada simulada e sensor. Salvar com recuperação em caso de arquivo incompleto.

Entrega: duas pessoas conseguem jogar no mesmo computador e comparar resultados preservados após fechar e abrir o aplicativo.

### 7 Acabamento visual e avaliação

Substituir placeholders pelos assets aceitos, ajustar iluminação, poses, partículas e sons. Gerar no Meshy os modelos artísticos que faltarem. Medir desempenho e legibilidade na televisão.

Entrega: primeira versão offline utilizável para sessões de teste, com lista de ajustes baseada na experiência real.

## Critérios de conclusão

| Área | Evidência necessária |
| --- | --- |
| Três faixas | Todas acompanham curvas e relevo; troca lateral não atravessa obstáculos |
| Obstáculos | Cada desafio tem resposta clara e pelo menos uma solução alcançável |
| Salto | Pulo manual e rampa têm decolagem, voo e pouso consistentes |
| Frenagem | Aviso antecipado permite atingir o limite da curva; meta mínima não contradiz a manobra |
| Progressão | Metas e velocidade param nos tetos configurados |
| Tolerância | Contagem de 10 segundos correta; sem cobrança em situações isentas |
| Descanso | Não soma pontos, metros ou tempo ativo; não apaga obstáculos; retomada segura |
| Hardware | Sem pulsos duplicados, travamento da renderização ou uso de dados antigos após desconexão |
| Animação | Mãos e pés acompanham bike; corpo não atravessa guidão ou galhos durante as ações |
| Perfis | Histórico de cada pessoa isolado e persistente entre execuções |
| Ranking | Mesma categoria usa percurso e regras comparáveis; origem da entrada registrada |
| Offline | Aplicativo abre e joga sem rede após instalado, sem depender de Meshy ou bibliotecas remotas |
| Desempenho | Medição na máquina alvo em trecho longo; meta inicial proposta de 1080p e 60 fps |
| Experiência | Usuário compreende as ações e avalia vontade de jogar outra tentativa e ajustes de esforço |

## Verificação prevista

Testar com lógica automatizada o gerador reproduzível, a validade de caminhos, os tetos de dificuldade, os temporizadores por estado e a persistência de resultados. Testar em Play Mode ações, colisões e pausa durante salto/curva. Avaliar manualmente câmera, sensação de velocidade, animações, controle e conforto das regras na bike.

Os testes serão escritos junto aos sistemas correspondentes; a documentação não cria a aparência de um MVP implementado.
