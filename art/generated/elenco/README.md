# Elenco e bicicletas

[Arquivo editável no Blender](../../source-assets/ciclistas/Elenco.blend) · [Antes e depois das quatro ciclistas](Comparacao.jpg) · [Vista frontal](Frente.jpg) · [Retratos](Rostos.jpg) · [Perfil dos capacetes](Capacetes.jpg) · [Ciclistas femininas](Ciclistas.jpg) · [Conjuntos](Elenco.jpg) · [Costas](Costas.jpg) · [Bicicletas](Bikes.jpg)

A coleção reúne quatro homens, quatro mulheres e oito bicicletas. O primeiro personagem é a revisão do Serra 07. O modelo anterior continua em `Serra07.blend`. As malhas e os materiais desta coleção foram criados no Blender a partir da direção visual do projeto.

## Usar no Blender

- Em **00 Elenco**, pressione Espaço para ver os oito conjuntos pedalando. Uma volta dura 48 quadros a 48 fps.
- Em **01 Provador**, selecione **ESCOLHA** na coleção **Trocar conjunto**. Em **Propriedades do objeto → Propriedades personalizadas**, escolha **Ciclista** e **Bicicleta** de 1 a 8. Os dois valores são independentes. A tabela mostra as combinações iniciais.
- Nas cenas **10 a 17**, edite as peças, os materiais e a armadura de cada ciclista ou as partes da bike. As cenas compartilham os modelos com a galeria e o provador.
- Para examinar os olhos, os lábios e as aberturas do casco, vá ao quadro 1 da cena individual. Em **Estúdio**, selecione a câmera **05 Rosto** ou **06 Capacete** e pressione **Ctrl + 0 do teclado numérico**. Use **F12** para renderizar com os materiais finais.
- Para usar os modelos em outro arquivo, acrescente as coleções de personagens e bikes com **Arquivo → Acrescentar**. Os movimentos de cabelo e capacete acompanham o osso da cabeça.

| Escolha | Cena | Ciclista | Bicicleta | Tipo |
|---|---|---|---|---|
| 1 | 10 | [Davi 07](Ciclistas/M07/) | [Serra](Bikes/B07/) | MTB |
| 2 | 11 | [Caio 12](Ciclistas/M12/) | [Vértice](Bikes/B12/) | Estrada |
| 3 | 12 | [Bento 24](Ciclistas/M24/) | [Faísca](Bikes/B24/) | Enduro |
| 4 | 13 | [Raul 36](Ciclistas/M36/) | [Duna](Bikes/B36/) | Gravel |
| 5 | 14 | [Isa 15](Ciclistas/F15/) | [Maré](Bikes/B15/) | Urbana |
| 6 | 15 | [Bia 28](Ciclistas/F28/) | [Aurora](Bikes/B28/) | Contrarrelógio |
| 7 | 16 | [Yumi 43](Ciclistas/F43/) | [Sakura](Bikes/B43/) | Fixa |
| 8 | 17 | [Joana 58](Ciclistas/F58/) | [Cerrado](Bikes/B58/) | Fat bike |

## Expressões

As cenas individuais usam a câmera **05 Rosto** para mostrar o olhar e a expressão de cada ciclista. Davi, Isa e Joana têm sorrisos abertos com dentes modelados. A Isa tem sardas, e o Raul tem linhas de expressão junto aos olhos e bochechas. Caio, Bia e Yumi sorriem de boca fechada. Bento tem uma expressão concentrada.

Na comparação das quatro ciclistas, cada par de retratos usa o mesmo enquadramento e a mesma luz. A vista frontal permite conferir a posição das pupilas dentro das pálpebras. Em cada rosto, os dois olhos miram um ponto em comum à distância.

Para editar, abra a coleção **Corpo e rosto** na cena de cada personagem. As pálpebras e os lábios fazem parte da malha **01 Face**. Os olhos, as sobrancelhas, os dentes e as marcas de expressão ficam em objetos separados. As expressões e a direção do olhar são fixas e acompanham o osso da cabeça durante a pedalada.

## Arquivos para integração

O exportador reduz a malha do rosto, do casco e do cabelo na nuca apenas na cópia para FBX. Mantém os contornos entre materiais e transfere os tons da pele para o atlas de cor. Os oito ciclistas exportados têm entre 75.222 e 90.558 triângulos cada.

Cada pasta de ciclista contém `Rider.fbx` em pose de repouso com um material, um esqueleto de 18 ossos e no máximo quatro influências por vértice. O atlas usa regiões compartilhadas por material. O mapa `RiderKit.png` guarda em RGBA as máscaras de camisa, bermuda, sapatilhas e capacete. A cor usa sRGB. O mapa de normais tangentes e o mapa de superfície (rugosidade em G, metal em B) usam espaço linear.

Cada pasta de bicicleta tem seu próprio `Bike.fbx`, atlas de cor, normais e superfície. As sete peças são `Frame`, `FrontWheel`, `RearWheel`, `CrankLeft`, `CrankRight`, `PedalLeft` e `PedalRight`. As rodas têm pivôs nos cubos. O guidão, o selim e os pedais mantêm os mesmos pontos de encaixe nas oito bikes para permitir as trocas. A pedalada de demonstração fica no Blender. No Unity, o jogo gira rodas e pedivelas a partir da velocidade e da cadência. As mãos seguem o guidão e os pés seguem a posição de cada pedal.

O segundo canal UV do ciclista guarda o índice do painel de tecido e da peça. Cada linha de `RiderStyles.png` corresponde a um dos oito uniformes, na ordem da tabela. Os painéis de mangas, camisa e pernas vêm das faces correspondentes no Blender. O corte, o número, os acessórios e a geometria do capacete acompanham a pessoa. O quadro usa o canal vermelho de `BikeKit.png`.

## Reexportar

Execute na raiz do projeto com o Blender 5.2.1 em segundo plano. O exportador usa o módulo local `export_serra07.py`, atualiza os arquivos FBX e os mapas nas subpastas desta coleção e preserva as cenas no disco.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background \
  art/source-assets/ciclistas/Elenco.blend --python-exit-code 1 \
  --python art/tools/export_elenco.py
```

Para atualizar apenas os ciclistas, acrescente `-- --riders-only` ao comando. Para sincronizar os arquivos gerados com `Game/Assets/Trilha/Resources/Elenco`, rode `python3 art/tools/sync_elenco.py` na raiz. A sincronização preserva os GUIDs e os ajustes de importação existentes.

A verificação no Blender percorreu as 64 seleções do provador, mediu os pontos de contato dos oito conjuntos no ciclo de pedalada e reimportou os 16 arquivos FBX. O desvio máximo das articulações de punho e tornozelo em relação aos alvos ficou abaixo de 0,01 mm. A [verificação do Unity](../../../docs/verificacao-mvp.md#elenco-no-unity) também cobre as 64 combinações.
