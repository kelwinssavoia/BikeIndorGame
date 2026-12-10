# Decisões e pendências

Registro atualizado em 10 de dezembro de 2026. As decisões incluem o planejamento e os ajustes verificados no segundo build jogável.

## Decisões definidas

| Tema | Definição |
| --- | --- |
| Finalidade | Uso pessoal para tornar o exercício envolvente, com desafio, variedade e competição |
| Engine | Unity |
| Ambiente de desenvolvimento | Codex, Unity 6.7 LTS (`6000.7.0f1`) ARM64, URP e C#; projeto em `Game/` no Mac |
| Primeiro modo | Runner infinito de bike em trilha; expansão posterior para exploração, aventura e história |
| Percurso | Três faixas na mesma trilha, curvas automáticas e mudanças de relevo |
| Ações | Trocar de faixa, pular, abaixar e frear com controle; pedalada controla avanço |
| Obstáculos | Buracos, troncos, galhos baixos, rampas, vãos e curvas técnicas |
| Progressão | Dificuldade por distância ativa; velocidade mínima e velocidade máxima com tetos |
| Ritmo | Tolerância de 10 segundos abaixo da meta; exceções para frenagem, voo e descanso |
| Descanso | Intervalos programados e opção de solicitar descanso |
| Competição | Perfis locais, ranking offline, recordes pessoais e histórico |
| Comparabilidade | Desafios com percurso e regras reproduzíveis; trilha livre em categoria própria |
| Direção visual | Concept art aprovado, floresta low poly e obstáculos legíveis |
| Assets | Comunidade primeiro; bibliotecas de animação; Meshy 3D no Codex para modelos artísticos adicionais |
| Hardware | Sensor atual reaproveitado por corte e solda aos jumpers, ESP32 WROOM DevKit 38 pinos USB-C e cabo de dados existente |
| Ferramenta Meshy | Capacete e tronco consumiram 10 créditos na v2. A onça consumiu 21 na v3 e 30 na revisão de modelo e animações da v4. A v5 acrescentou 12 créditos de animação. Total da onça de 63 dos 1.000 autorizados e saldo de 1.707 |

## Comportamentos de referência para implementar e testar

- Ao esgotar a tolerância de ritmo, entrar em recuperação; colisão ou saída de pista encerra a tentativa.
- A queda abaixo da meta é contínua: recuperar o ritmo de forma estável cancela a contagem.
- Pausar ou descansar congela a situação de jogo e os indicadores competitivos; não elimina obstáculos para facilitar a passagem.
- Retomar oferece preparação, sem colocar o jogador imediatamente numa manobra crítica.
- Um desafio usa a mesma semente e versão de regras, evitando diferenças ocultas entre tentativas comparadas.
- Mudanças de dificuldade não aumentam indefinidamente a exigência física ou o ritmo visual.

Esses comportamentos consolidam as propostas discutidas; podem ser ajustados a partir do primeiro teste jogável. Alterações que afetem os recordes criam uma nova versão de regras.

## Pendências para fechar na implementação

| Pendência | Como resolver |
| --- | --- |
| Nome definitivo | Escolher depois de validar a experiência |
| Computador e sistema de execução | Confirmar a máquina conectada à TV; o host atual de desenvolvimento é macOS |
| Pacotes adicionais | Base fixada no manifesto e no lockfile; validar cada pacote adicional antes de incorporar |
| Local do sensor e pulsos por volta | Validar quando o hardware chegar |
| Calibração, metas e tetos | Testar na bike; não derivar potência ou carga do sensor |
| Frequência e duração do descanso | Configurar e avaliar com o usuário; nenhum protocolo de treino foi definido |
| Frenagem e velocidade mínima | Testar resposta do gatilho, desaceleração e antecipação dos avisos |
| Geometria | Ajustar largura das faixas, curvas, saltos, distâncias e tempo de reação |
| Colisões | Avaliar tolerância visual e eventual proteção inicial |
| Pontuação | Fixar pesos, desempates e bônus após validar o movimento |
| Bibliotecas | Validar na TV a combinação de Idle e Crouch da biblioteca Kenney com a pedalada articulada |
| Metas de desempenho | Medir na máquina alvo; 1080p e 60 fps são uma meta inicial proposta |

## Expansões posteriores

Exploração livre, missões, história, base e equipamentos, novos biomas, fantasma pessoal, desafios adicionais, conexão sem fio e competição online. Essas ideias permanecem registradas, mas não condicionam a conclusão do MVP offline.
