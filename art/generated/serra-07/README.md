# Serra 07 · Ciclista masculino

[Modelo no Blender](../../source-assets/ciclistas/Serra07.blend) · [Pedalada](Pedalada.mp4) · [Corpo inteiro](Serra07.png) · [Rosto](Rosto.jpg) · [Costas](Costas.jpg)

Modelo original criado no Blender 5.2.1 para a trilha e o Circuito Neon. A paleta segue a [arte de referência da trilha](../../concept/trilha-gameplay-v1.png). A geometria, o rosto, o esqueleto e o uniforme foram feitos do zero. Os arquivos desta pasta ficam separados dos recursos em uso no Unity.

## Editar

Abra o arquivo e pressione Espaço para ver a pedalada a 60 rpm. Os quadros 1 a 48 formam uma volta. A chave no quadro 49 coincide com o início. As câmeras mostram o conjunto, as costas, o rosto e o perfil. Use a coleção MTB para conferir o encaixe ou oculte-a para trabalhar só no ciclista.

Os materiais têm a propriedade personalizada `rider_kit`. O valor 0 preserva a cor original. Os valores 1 a 4 correspondem a camisa, bermuda, sapatilhas e capacete. O exportador lê as cores, a rugosidade e o metal do Principled BSDF e gera um atlas de paleta. As faces do mesmo material compartilham uma região UV.

## Exportar

Na raiz do projeto, use o Blender em segundo plano para atualizar o FBX e os quatro mapas desta pasta. O comando preserva o arquivo de trabalho e a pasta `Game`.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background \
  art/source-assets/ciclistas/Serra07.blend --python-exit-code 1 \
  --python art/tools/export_serra07.py
```

| Arquivo | Conteúdo |
| --- | --- |
| `Rider.fbx` | Uma malha com 18 ossos, 59.762 triângulos e um material. O jogo controla a pose por `NightCyclist.cs`. A bicicleta, as câmeras e o ciclo de demonstração ficam no Blender. |
| `RiderColor.jpg` | Cor em sRGB |
| `RiderNormal.jpg` | Normal tangente em RGB linear |
| `RiderMask.jpg` | Rugosidade em G e metal em B, em espaço linear |
| `RiderKit.png` | Máscaras independentes de camisa, bermuda, sapatilhas e capacete em R, G, B e A |

Os cinco arquivos seguem os nomes de `Game/Assets/Trilha/Resources/Neon/Orla`. Na integração, preserve os arquivos `.meta` do projeto para manter os identificadores e a configuração de importação. A máscara usa os canais RGB mesmo quando o alfa vale zero.

## Verificação da primeira versão

No Blender, os ossos voltaram às posições iniciais no quadro 49. O FBX foi reimportado com uma malha, um material e os 18 ossos. Em uma cópia temporária do projeto Unity 6000.7.0f1, o controlador `NightCyclist` percorreu 48 posições do pedivela em cada uma das quatro situações testadas (Circuito Neon, trilha sentado, trilha agachado e trilha em pé). O desvio máximo registrado entre as articulações e os alvos de punho e tornozelo foi de 0,005 mm. O teste automatizado conferiu o carregamento dos mapas e o encaixe do esqueleto. As prévias visuais são renders do Blender.
