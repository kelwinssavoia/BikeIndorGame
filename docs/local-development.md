# Ambiente local com Unity e Codex

O Codex trabalha na pasta deste repositório: escreve C#, altera os arquivos do projeto e executa os comandos de validação. O Unity Editor importa os assets, compila os scripts, permite editar cenas e executa o jogo. Outro editor de código é opcional.

## Configuração escolhida

| Componente | Configuração |
| --- | --- |
| Host | macOS, Apple Silicon, 16 GB de memória |
| Gerenciador | Unity Hub 4.0.2 |
| Terminal | Unity CLI 1.1.0, comando `unity` |
| Engine | Unity 6.7 LTS, `6000.7.0f1`, ARM64 |
| Projeto | `Game/`, template Universal 3D (URP) |
| Plataforma inicial | macOS |
| Programação | C# pelo Codex |
| Integração com o Editor | Unity Pipeline `1.0.1` pela CLI oficial |
| Pacotes principais | URP `17.7.0`, Input System `6.7.0` |
| Licença local | Unity Personal ativada na configuração inicial |
| Ferramentas nativas | Xcode 26.4.1 e Git disponíveis |
| .NET externo | SDK 10.0.400 disponível; o Unity usa suas próprias ferramentas para compilar o jogo |

Os módulos de Android, iOS, Windows e WebGL ficam para quando houver necessidade de gerar uma versão para essas plataformas.

## Instalação em outro Mac

Com Homebrew instalado:

```sh
brew install --cask unity-hub unity-cli
unity install 6000.7.0f1 --architecture arm64 --set-default
unity auth login
```

Concluir o login no navegador e ativar uma licença na conta Unity. Para uso pessoal elegível, o Unity Hub permite adicionar Unity Personal. Não é preciso criar um projeto na nuvem.

O arquivo `Game/ProjectSettings/ProjectVersion.txt` fixa o Editor. As dependências devem ser preservadas em `Game/Packages/manifest.json` e `Game/Packages/packages-lock.json`.

## Trabalho diário

Na raiz do repositório:

```sh
# Abrir o projeto no Editor correto
unity open ./Game

# Conferir instalação e licença
unity editors --installed
unity license status
```

Ao iniciar o Editor por uma sessão de terminal do Codex, usar `unity open ./Game --wait` e manter essa sessão aberta durante o trabalho. Também é possível abrir `Game/` pela lista de projetos do Hub.

O pacote oficial Unity Pipeline está incluído no manifesto e permite ao Codex consultar o estado, recompilar e executar comandos pela CLI:

```sh
unity pipeline editors
unity status
unity recompile --project-path ./Game
unity command --project-path ./Game

# Executar e parar a cena aberta
unity command --project-path ./Game editor.playmode start
unity command --project-path ./Game editor.playmode stop
```

O Editor precisa estar aberto para esses comandos. Para uma compilação inicial dos scripts com o Editor fechado:

```sh
mkdir -p Game/Logs
/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -logFile "$PWD/Game/Logs/compile.log"
```

Não abrir duas instâncias do Unity sobre o mesmo projeto. Para compilar o aplicativo macOS com o Editor fechado:

```sh
unity build ./Game --target StandaloneOSX --output "$PWD/Builds/BikeIndoor.app"
```

Com o Editor aberto, o build também pode ser solicitado pela integração local:

```sh
unity command --project-path ./Game build run --target StandaloneOSX \
  --output-path "$PWD/Builds/BikeIndoor.app" --confirm true
unity command --project-path ./Game build status
```

O primeiro comando enfileira o build. No status, aguardar `completed` e conferir `result: Succeeded`.

Versionar `Assets/`, todos os `.meta`, `Packages/` e `ProjectSettings/`. O `.gitignore` exclui os caches, logs, preferências locais e builds. A primeira importação precisa baixar os pacotes e pode demorar; o jogo continua tendo como requisito funcionar offline.

## Validação inicial — 9 de dezembro de 2026

- Editor ARM64 instalado e licença Unity Personal ativa.
- Projeto aberto no Unity e conexão com Unity Pipeline funcionando.
- Recompilação pela CLI: zero erros e zero avisos.
- `SampleScene` executada e interrompida em Play Mode pela CLI; console sem erros.
- Build macOS concluído com `Succeeded`, zero erros e zero avisos, em aproximadamente 65 segundos.
- Aplicativo de teste gerado em `Builds/BikeIndoor.app`, aproximadamente 83 MB. Contém somente a cena padrão do template; a lógica da bike ainda será implementada.
- Manifesto e lockfile conferidos, assets com `.meta` e caches excluídos do Git.

Após a instalação e o build, o disco ficou com aproximadamente 8,5 GiB livres. Pacotes adicionais e novos alvos de exportação precisarão de mais espaço.

## Referências oficiais

- [Instalação e uso da Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli).
- [Comandos de Editor e projeto](https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands).
- [Unity Pipeline para automação do Editor](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package).

## Build do jogo

O build do MVP substitui o aplicativo inicial da cena de exemplo. O alvo continua sendo macOS, com a cena `Assets/Scenes/Trilha.unity`. Para os testes automatizados de percurso, USB e player nativo, consulte o [registro de verificação](verificacao-mvp.md).
