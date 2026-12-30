# Atlas

Atlas é um assistente pessoal em C# para Windows que usa o Gemini para interpretar mensagens em linguagem natural e transformá-las em respostas de texto e planos de ações no computador. O projeto combina uma interface de console, histórico persistente de conversas, execução de comandos locais com autorização e módulos separados para IA e voz.

> Estado atual: o projeto é um assistente de console funcional em desenvolvimento. O fluxo principal usa Gemini + registro de comandos + autorização + execução sequencial. Síntese de voz, reconhecimento de fala e outras áreas possuem interfaces ou implementações parciais, mas nem todo o módulo está conectado ao `Atlas.App`.

## Visão geral

O fluxo principal de uma interação é:

1. O usuário digita uma frase no console.
2. `AtlasRuntimeService` encaminha a entrada para `AtlasInteractionService`.
3. `GeminiAtlasAI` envia o histórico da sessão e a nova mensagem ao Gemini.
4. A resposta chega como JSON com uma mensagem opcional e uma lista opcional de comandos.
5. `PlanBuilder` converte os comandos da IA para `ExecutionPlan`.
6. `PlanExecutor` executa os comandos, um por vez, pelo `AuthorizingCommandExecutor`.
7. `AuthorizingCommandExecutor` consulta o `CommandAuthorizationService`: valida os parâmetros, classifica o risco e, se for alto, pergunta ao usuário. Comando negado não é executado.
8. Se autorizado, o `CommandExecutor` consulta o `CommandRegistry` e chama o comando correspondente.
9. O resultado da execução é enviado de volta ao Gemini para gerar um feedback curto ao usuário.

Exemplo de resposta esperada da IA:

```json
{
  "message": "Vou abrir o bloco de notas.",
  "commands": [
    {
      "commandName": "open_application",
      "parameters": {
        "application": "notepad.exe"
      }
    }
  ],
  "speech": {
    "emotion": "natural",
    "pace": "normal",
    "energy": "moderada",
    "style": "descontraído"
  }
}
```

## Estrutura da solução

| Projeto | Responsabilidade |
|---|---|
| `Atlas.App` | Aplicação de console executável. Inicializa IA, histórico, confirmação no console e runtime. |
| `Atlas.Core` | Modelo de comandos, registro, autorização, execução de planos, integração com Windows e tipos de domínio. |
| `Atlas.IA` | Integração com Gemini, instruções do assistente, sessão/histórico e construção de planos. |
| `Atlas.Runtime` | Fachada que conecta entrada do usuário ao fluxo completo de interação. |
| `Atlas.Voz` | Perfil de voz, interfaces de fala e implementação de síntese TTS via Gemini. |
| `Atlas.Testes` | Projeto MSTest com testes unitários (fakes, sem Windows nem Gemini) e um teste de integração. |

A solução é definida em [Atlas.Core/Atlas.slnx](Atlas.Core/Atlas.slnx).

## Dependências entre projetos

```text
Atlas.App
├── Atlas.IA
│   └── Atlas.Core
└── Atlas.Runtime
    ├── Atlas.Core
    ├── Atlas.IA
    └── Atlas.Voz

Atlas.Voz
├── Atlas.Core
└── Atlas.IA

Atlas.Testes
├── Atlas.Core
├── Atlas.IA
├── Atlas.Runtime
└── Atlas.Voz
```

Tecnologias principais:

- C#
- .NET 10
- Windows Forms / `System.Windows.Forms`
- P/Invoke da API Win32 (`user32.dll`)
- Google GenAI SDK para .NET
- Gemini para geração de texto
- Gemini TTS para áudio
- MSTest

Todos os projetos usam `net10.0-windows`, com suporte a Windows Forms habilitado onde necessário.

## Projetos em detalhe

### Atlas.App

Ponto de entrada da aplicação. O loop do console:

- cria o diretório `%LOCALAPPDATA%\AtlasOS`;
- usa `%LOCALAPPDATA%\AtlasOS\conversation-history.json` como histórico;
- cria `AtlasAIService` com um `ConsoleConfirmationProvider`;
- cria `AtlasRuntimeService`;
- lê linhas até o usuário digitar `sair`;
- imprime a mensagem do Atlas;
- imprime falha de execução, quando houver;
- captura e imprime exceções gerais.

`ConsoleConfirmationProvider` pergunta `Permitir? [s/N]` para comandos de risco. Só `s` ou `sim` autorizam; qualquer outra resposta, ou entrada encerrada, nega.

Arquivos principais: [Atlas.App/Program.cs](Atlas.App/Program.cs), [Atlas.App/ConsoleConfirmationProvider.cs](Atlas.App/ConsoleConfirmationProvider.cs)

### Atlas.IA

Responsável por conversar com o Gemini e converter o JSON recebido em tipos C#.

Arquivos importantes:

- [Atlas.IA/Services/AtlasAIService.cs](Atlas.IA/Services/AtlasAIService.cs): composição da IA, registro dos comandos disponíveis, autorização e criação dos executores. Exige um `ICommandConfirmationProvider` (use `DenyAllConfirmationProvider` quando não houver usuário presente).
- [Atlas.IA/Services/AtlasInteractionService.cs](Atlas.IA/Services/AtlasInteractionService.cs): orquestra chamada à IA, criação do plano e feedback pós-execução.
- [Atlas.IA/Services/PlanBuilder.cs](Atlas.IA/Services/PlanBuilder.cs): converte `AICommand` em `CommandRequest`, inclusive valores JSON primitivos.
- [Atlas.IA/Gemini/GeminiAtlasAI.cs](Atlas.IA/Gemini/GeminiAtlasAI.cs): integração com Gemini.
- [Atlas.IA/Gemini/AtlasSystemInstruction.cs](Atlas.IA/Gemini/AtlasSystemInstruction.cs): personalidade e regras de resposta.
- [Atlas.IA/Capabalities/AtlasCapabilities.cs](Atlas.IA/Capabalities/AtlasCapabilities.cs): catálogo enviado ao modelo com comandos e parâmetros.
- [Atlas.IA/Conversation/JsonConversationHistory.cs](Atlas.IA/Conversation/JsonConversationHistory.cs): persistência assíncrona do histórico em JSON.
- [Atlas.IA/Conversation/ConversationSession.cs](Atlas.IA/Conversation/ConversationSession.cs): estado da conversa da execução atual.

`GeminiAtlasAI` usa o modelo configurado no código como `gemini-3.5-flash-lite` e solicita `application/json` nas respostas. A mesma instrução de sistema e o mesmo catálogo de capacidades são enviados em novas mensagens e no pedido de feedback após execução.

O histórico persistido por `JsonConversationHistory` não é recarregado automaticamente em `ConversationSession` no início da aplicação. A sessão mantém apenas as mensagens adicionadas durante o processo, enquanto o arquivo JSON é usado como armazenamento persistente pela implementação.

### Atlas.Core

Contém o domínio independente da apresentação de console.

Tipos principais:

- `ICommand`: contrato de um comando.
- `CommandRequest`: nome do comando, parâmetros e contexto.
- `CommandParameters`: dicionário interno dos parâmetros convertidos. `Get<T>`/`TryGet<T>` convertem tipos compatíveis (`long`, `double` ou `"500"` para `int`).
- `ExecutionPlan`: lista ordenada de `CommandRequest`.
- `CommandResult`: resultado individual de um comando.
- `PlanResult`: resultado agregado do plano.
- `CommandRegistry`: registro case-insensitive de comandos.
- `CommandExecutor`: procura o comando e captura exceções.
- `AuthorizingCommandExecutor`: decorator que autoriza cada comando antes de repassá-lo ao `CommandExecutor`.
- `PlanExecutor`: executa os comandos em sequência e para no primeiro erro.

Autorização (`Atlas.Core/Authorization`):

- `CommandRiskClassifier`: valida parâmetros e classifica o risco (`Low`, `Medium`, `High`). Função pura, sem efeitos.
- `CommandAuthorizationService`: usa o classificador e, quando o risco atinge o limite configurado, pede confirmação por `ICommandConfirmationProvider`.
- `AuthorizationOptions`: limite de confirmação (padrão: `High`), lista de aplicativos confiáveis e limites da tela.
- `DenyAllConfirmationProvider`: nega toda confirmação, para execuções sem usuário.

Arquivos relevantes:

- [Atlas.Core/Registry/CommandRegistry.cs](Atlas.Core/Registry/CommandRegistry.cs)
- [Atlas.Core/Executor/CommandExecutor.cs](Atlas.Core/Executor/CommandExecutor.cs)
- [Atlas.Core/Executor/AuthorizingCommandExecutor.cs](Atlas.Core/Executor/AuthorizingCommandExecutor.cs)
- [Atlas.Core/Executor/PlanExecutor.cs](Atlas.Core/Executor/PlanExecutor.cs)
- [Atlas.Core/Authorization](Atlas.Core/Authorization)
- [Atlas.Core/Models](Atlas.Core/Models)
- [Atlas.Core/Commands](Atlas.Core/Commands)

### Atlas.Runtime

`AtlasRuntimeService` é uma camada pequena sobre `AtlasAIService.Interaction`:

```csharp
await runtime.ProcessAsync(input);
```

O método valida o texto e delega `ProcessAsync(input, session)` para o serviço de interação.

Arquivo principal: [Atlas.Runtime/Services/AtlasRuntimeService.cs](Atlas.Runtime/Services/AtlasRuntimeService.cs)

### Atlas.Voz

Contém os elementos experimentais ou preparados para voz:

- `ITextToSpeech`: conversão de texto em áudio.
- `ISpeechToText`: contrato ainda sem implementação concreta.
- `GeminiTextToSpeech`: faz uma requisição HTTP ao Gemini TTS, recebe PCM codificado em Base64 e gera um WAV monofônico de 24 kHz em memória.
- `VoiceProfileLoader`: carrega o perfil de voz de JSON.
- [Atlas.Voz/Config/voice-profile.json](Atlas.Voz/Config/voice-profile.json): perfil atual, em português brasileiro.

O áudio é reproduzido de forma síncrona pelo `SoundPlayer` do Windows. A classe TTS atualmente não está integrada ao loop de console nem chamada automaticamente pelo `AtlasRuntimeService`.

O modelo TTS configurado no código é `gemini-3.1-flash-tts-preview`.

### Atlas.Testes

Projeto MSTest. Os testes unitários usam fakes (`Atlas.Testes/Fakes`) e não tocam no Windows nem no Gemini.

Cobertura atual:

- `CommandParametersTests`: leitura e conversão de parâmetros.
- `PlanBuilderTests`: conversão de JSON para parâmetros tipados.
- `PlanExecutorTests`: execução em ordem e parada no primeiro erro.
- `Registry/CommandRegistryTests`: registro, busca case-insensitive e erros.
- `SendKeysEscaperTests`: escape dos caracteres especiais do SendKeys.
- `CommandRiskClassifierTests`: risco por comando, validação de teclas, atalhos, coordenadas, aplicativos e operações com arquivos.
- `FileCommandsTests`: listagem, pesquisa, criação de pastas e validação de arquivos.
- `RunScriptTests`: restrições de diretório e extensão para execução de scripts.
- `FileCommandsTests`: listagem, pesquisa, criação de pastas e validação de arquivos.
- `CommandAuthorizationServiceTests`: confirmação conforme o risco e o limite configurado.
- `AuthorizingCommandExecutorTests`: bloqueio de comandos negados e fluxo completo registro + autorização + plano.
- [Atlas.Testes/GeminiTests.cs](Atlas.Testes/GeminiTests.cs): teste de integração (`[TestCategory("Integration")]`) que chama a API Gemini de verdade.
- [Atlas.Testes/PlanTests.cs](Atlas.Testes/PlanTests.cs): classe vazia reservada para testes de voz/plano.
- [Atlas.Testes/Test1.cs](Atlas.Testes/Test1.cs): teste vazio.

Não há testes cobrindo os executores reais (`SendKeys`, Win32) nem o fluxo com o Gemini.

## Comandos disponíveis

Os comandos são registrados em `AtlasAIService`:

| Nome | Classe | Parâmetros | Risco padrão | Comportamento |
|---|---|---|---|---|
| `open_application` | `OpenApplication` | `application: string` | Baixo se for nome simples da lista de confiáveis; alto caso contrário | Inicia um executável ou caminho com `Process.Start` e `UseShellExecute`. |
| `wait` | `Wait` | `milliseconds: int` | Baixo | Aguarda pelo tempo informado com `Task.Delay`. |
| `write_text` | `WriteText` | `text: string` | Médio | Envia texto literal para a janela ativa usando `SendKeys.SendWait` (caracteres especiais são escapados). |
| `click` | `Click` | `x: int`, `y: int` | Médio | Move o cursor e envia botão esquerdo para baixo/cima por Win32. |
| `move_mouse` | `MoveMouse` | `x: int`, `y: int` | Baixo | Move o cursor para uma posição absoluta por `SetCursorPos`. |
| `press_key` | `PressKey` | `key: string` | Baixo (navegação) ou médio | Pressiona uma tecla suportada por `SendKeys`. |
| `hotkey` | `Hotkey` | `keys: string` | Baixo, médio ou alto conforme o atalho | Converte uma combinação como `CTRL+SHIFT+S` para `SendKeys`. |
| `list_files` | `ListFiles` | `directory: string` | Baixo | Lista arquivos e pastas de um diretório, limitado a 100 itens. |
| `search_files` | `SearchFiles` | `directory: string`, `search_term: string`, `recursive?: bool` | Baixo | Pesquisa nomes de arquivos; busca recursiva opcional, limitada a 10 níveis. |
| `open_file` | `OpenFile` | `path: string` | Baixo | Abre arquivos comuns no aplicativo padrão; bloqueia executáveis, scripts e atalhos. |
| `create_folder` | `CreateFolder` | `path: string` | Médio | Cria uma pasta e os diretórios intermediários necessários. |
| `run_script` | `RunScript` | `path: string`, `arguments?: string[]`, `timeout_seconds?: int` | Médio | Executa scripts Python (.py) ou AutoHotkey (.ahk) em diretórios autorizados; captura saída/erros e limita a execução a 300 segundos. |

### Formato de parâmetros

`PlanBuilder` converte `JsonElement` para:

- `string`;
- `int`;
- `long`;
- `double`;
- `bool`;
- `string[]` para arrays compostos apenas por textos (usado em argumentos de scripts);
- texto bruto como fallback;
- `null` em tipos nulos.

Os comandos retornam `CommandResult.Success`, `CommandResult.Message` e, em falhas inesperadas, `CommandResult.Exception`.

## Fluxo de execução

Um plano é executado da seguinte forma:

```text
AtlasResponse.Commands
  -> PlanBuilder.Build
  -> ExecutionPlan
  -> PlanExecutor.ExecuteAsync
  -> AuthorizingCommandExecutor.ExecuteAsync para cada comando
       -> CommandAuthorizationService.AuthorizeAsync
            -> CommandRiskClassifier.Assess (valida e classifica)
            -> ICommandConfirmationProvider.ConfirmAsync (se risco >= limite)
       -> negado: CommandResult.Success = false (o comando não roda)
  -> CommandExecutor.ExecuteAsync
  -> CommandRegistry.TryGet
  -> ICommand.ExecuteAsync
```

O `PlanExecutor` interrompe no primeiro `CommandResult.Success == false`, inclusive quando o usuário nega um comando. Comandos anteriores do mesmo plano já foram executados. O resultado é enviado ao Gemini em uma chamada separada com instruções para não gerar novas ações e produzir apenas uma mensagem curta sobre o resultado.

## Configuração

### Pré-requisitos

- Windows
- .NET SDK 10
- Visual Studio 2026 ou outro ambiente compatível com `net10.0-windows`
- Uma chave da API Gemini

### Variável de ambiente

Configure `GEMINI_API_KEY` antes de iniciar:

PowerShell:

```powershell
$env:GEMINI_API_KEY = "SUA_CHAVE"
```

Prompt de comando:

```cmd
set GEMINI_API_KEY=SUA_CHAVE
```

O SDK Gemini usado por `GeminiAtlasAI` também pode exigir que o ambiente de credenciais seja reconhecido pelo `Google.GenAI.Client`. Não versione a chave no repositório ou em arquivos de configuração.

### Perfil de voz

O perfil padrão fica em [Atlas.Voz/Config/voice-profile.json](Atlas.Voz/Config/voice-profile.json):

```json
{
  "voiceName": "Sulafat",
  "language": "pt-BR",
  "identity": "...",
  "defaultPace": "normal",
  "defaultEnergy": "moderada",
  "allowEmotion": true,
  "allowPaceVariation": true,
  "allowEnergyVariation": true,
  "allowHumor": true
}
```

## Como executar

No diretório da raiz:

```powershell
dotnet restore ".\Atlas.Core\Atlas.slnx"
dotnet run --project ".\Atlas.App\Atlas.App.csproj"
```

Alternativamente, abra [Atlas.Core/Atlas.slnx](Atlas.Core/Atlas.slnx) no Visual Studio e execute `Atlas.App`.

O aplicativo iniciará o prompt:

```text
Atlas OS
Digite 'sair' para encerrar.

Você >
```

Exemplos de pedidos compatíveis:

```text
Abra o bloco de notas
Aguarde 2 segundos
Escreva Olá, Atlas
Pressione enter
Execute o atalho CTRL+A
Mova o mouse para 500, 300
Clique em 500, 300
```

Pedidos de risco alto, como abrir `cmd.exe` ou executar `ALT+F4`, mostram uma confirmação antes de rodar:

```text
[Confirmação] Ação de risco alto solicitada pelo Atlas
  Executar o atalho ALT+F4
  Permitir? [s/N]
```

Digite `sair` para encerrar.

## Executando testes

Com o SDK instalado, apenas os testes unitários (recomendado):

```powershell
dotnet test ".\Atlas.Core\Atlas.slnx" --filter "TestCategory!=Integration"
```

Todos os testes, incluindo o de integração:

```powershell
dotnet test ".\Atlas.Core\Atlas.slnx"
```

O teste de integração chama a API Gemini e pode abrir aplicativos e digitar no computador. Execute-o com cuidado e não use em um ambiente onde a abertura de aplicativos e o controle de teclado/mouse sejam indesejados.

## Persistência

Por padrão, o console usa:

```text
%LOCALAPPDATA%\AtlasOS\conversation-history.json
```

O arquivo guarda uma lista JSON de mensagens:

```json
{
  "role": "user",
  "content": "..."
}
```

Veja [Atlas.IA/Models/ConversationMessage.cs](Atlas.IA/Models/ConversationMessage.cs) e [Atlas.IA/Conversation/JsonConversationHistory.cs](Atlas.IA/Conversation/JsonConversationHistory.cs).

## Segurança e comportamento local

Este projeto permite que a IA provoque efeitos reais no sistema operacional:

- abrir aplicativos;
- digitar em qualquer aplicação ativa;
- pressionar teclas e combinações;
- mover o ponteiro;
- clicar;
- aguardar.

Toda execução passa por `AuthorizingCommandExecutor` antes de chegar ao comando. As regras atuais:

- **Parâmetros inválidos são recusados** sem executar nada (ausentes, de tipo errado, coordenadas fora da tela).
- **Teclas e atalhos só aceitam um vocabulário conhecido** (teclas nomeadas, F1–F24, letras e dígitos). Sequências cruas do `SendKeys`, como `%{F4}`, são recusadas em `press_key` e `hotkey`. `write_text` escapa os caracteres especiais e digita sempre texto literal.
- **Aplicativos:** só nomes simples da lista de confiáveis (`AuthorizationOptions.TrustedApplications`, padrão: `notepad`, `calc`, `mspaint`, `explorer`) abrem sem confirmação. Caminhos, URLs e qualquer outro executável pedem confirmação.
- **Atalhos destrutivos** (`ALT+F4`, `CTRL+W`, `CTRL+Q`, `SHIFT+DELETE`, `CTRL+SHIFT+ESC` etc.) têm risco alto e pedem confirmação.
- **Abertura de arquivos:** `open_file` é risco baixo para documentos e arquivos comuns, mas bloqueia extensões que iniciam programas, scripts ou atalhos (como `.exe`, `.bat`, `.cmd`, `.ps1`, `.vbs`, `.js`, `.py`, `.ahk`, `.msi`, `.scr`, `.lnk` e `.url`). A execução de aplicativos deve passar por `open_application`, com a classificação de risco correspondente.
- **Execução de scripts:** `run_script` aceita somente `.py` e `.ahk` existentes dentro de `AuthorizationOptions.AllowedScriptDirectories`. O padrão é `%LOCALAPPDATA%\AtlasOS\Scripts`. Python e AutoHotkey são iniciados sem shell, com argumentos separados, captura de saída/erros e timeout padrão de 30 segundos (máximo 300). Configure `PythonExecutable` e `AutoHotkeyExecutable` se os interpretadores não estiverem no PATH. A execução é classificada como risco médio. A lista de diretórios limita de onde os scripts podem ser iniciados, mas não isola o código: um script autorizado continua podendo acessar recursos permitidos à conta do Windows que executa o Atlas.
- **Comandos sem política definida** têm risco alto. Um comando novo pede confirmação até ser classificado em `CommandRiskClassifier`.
- **Falha fechada:** se a autorização lançar exceção, o comando não é executado.
- **O texto exibido na confirmação é sanitizado** (sem quebras de linha, caracteres de controle ou de inversão de texto, e truncado), para que a IA não forje o prompt.

Por padrão só o risco alto exige confirmação; comandos de risco médio, incluindo `run_script`, são autorizados automaticamente. Para exigir confirmação também em cliques, digitação e execução de scripts:

```csharp
var options = AuthorizationOptions.CreateDefault(CommandRiskLevel.Medium);
var atlasAI = new AtlasAIService(historyFile, new ConsoleConfirmationProvider(), options);
```

Limitações conhecidas:

- O Atlas não sabe qual janela está ativa. `write_text` e `press_key` (por exemplo `ENTER`) vão para a janela em foco, que pode ser um terminal. Risco médio por padrão não pede confirmação.
- A autorização é por comando, no momento da execução. Comandos anteriores de um plano que depois é negado já foram executados.
- Aplicativos da lista de confiáveis são resolvidos pelo Windows (PATH e diretório atual); a lista não verifica o caminho resolvido.

Consequências práticas:

- revise instruções e parâmetros gerados pela IA;
- não execute solicitações não confiáveis;
- não exponha a chave Gemini;
- considere que `SendKeys` afeta a janela ativa no momento da execução.

## Estado conhecido e áreas incompletas

- Não há interface gráfica; a interação atual é somente por console.
- Não há entrada de voz implementada: `ISpeechToText` existe, mas não há um serviço concreto.
- TTS existe, mas não está conectado ao `Atlas.App`.
- `SpeechDirective` é interpretado pela instrução da IA e pelo TTS, mas não há reprodução automática no fluxo principal.
- `JsonConversationHistory` persiste mensagens, mas `ConversationSession` não é preenchido automaticamente com o histórico anterior ao iniciar.
- Há classes placeholder (`Class1.cs`, `Class2.cs`) e código de teste vazio (`Test1.cs`, `PlanTests.cs`).
- Os nomes de pasta/namespace `Atlas.IA/Capabalities` e `Atlas.IA/Capabilities` devem ser tratados como parte do estado atual do projeto, não como API externa estável.
- O teste de runtime depende de API Gemini e pode abrir o bloco de notas e controlar o teclado.
- Em `press_key` e `hotkey`, teclas de função (`F4`, `F5`...) são enviadas ao `SendKeys` sem chaves (`{F4}`), o que não as aciona. A autorização as aceita e classifica, mas os comandos ainda precisam ser corrigidos.

## Convenções para manutenção

- Projeto novo deve apontar para os projetos existentes por `ProjectReference`, seguindo os modelos dos `.csproj`.
- Comandos novos devem implementar `ICommand`, retornar `CommandResult` e ser registrados em `AtlasAIService`.
- Comandos novos devem ser classificados em `CommandRiskClassifier` (validação de parâmetros e nível de risco), com testes em `CommandRiskClassifierTests`.
- O nome em `ICommand.CommandName` deve coincidir exatamente com `commandName` descrito em `AtlasCapabilities.Text`.
- Comandos que dependem de parâmetros devem validar antes de chamar Windows Forms, P/Invoke ou processos externos. Prefira `Parameters.TryGet<T>` a `Get<T>` para distinguir parâmetro ausente de valor padrão.
- Texto livre enviado ao `SendKeys` deve passar por `SendKeysEscaper.Escape`.
- Use `ArgumentException.ThrowIfNullOrWhiteSpace` ou `ArgumentNullException.ThrowIfNull` em entradas públicas.
- Preserve o formato JSON da IA: `message`, `commands` e, opcionalmente, `speech`.
- Prefira interfaces e composição em `AtlasInteractionService` para facilitar testes sem Gemini e sem ações reais.
- Não registre credenciais, histórico pessoal ou dados locais em arquivos versionados.

## Pontos de entrada para Claude

Ao continuar o projeto, comece pelos seguintes arquivos:

1. [Atlas.App/Program.cs](Atlas.App/Program.cs): loop e inicialização.
2. [Atlas.IA/Services/AtlasAIService.cs](Atlas.IA/Services/AtlasAIService.cs): composição principal, comandos registrados e autorização.
3. [Atlas.IA/Services/AtlasInteractionService.cs](Atlas.IA/Services/AtlasInteractionService.cs): fluxo completo da interação.
4. [Atlas.IA/Gemini/GeminiAtlasAI.cs](Atlas.IA/Gemini/GeminiAtlasAI.cs): contrato com Gemini.
5. [Atlas.IA/Services/PlanBuilder.cs](Atlas.IA/Services/PlanBuilder.cs): conversão de JSON para plano.
6. [Atlas.Core/Executor/PlanExecutor.cs](Atlas.Core/Executor/PlanExecutor.cs): execução sequencial.
7. [Atlas.Core/Executor/AuthorizingCommandExecutor.cs](Atlas.Core/Executor/AuthorizingCommandExecutor.cs) e [Atlas.Core/Authorization](Atlas.Core/Authorization): autorização antes da execução.
8. [Atlas.Core/Executor/CommandExecutor.cs](Atlas.Core/Executor/CommandExecutor.cs): resolução e tratamento de erros.
9. [Atlas.Core/Commands](Atlas.Core/Commands): implementação dos efeitos locais.
