using Atlas.Core.Authorization;
using Atlas.Core.Authorization.Interfaces;
using Atlas.Core.Commands.Keyboard;
using Atlas.Core.Commands.Files;
using Atlas.Core.Commands.Mouse;
using Atlas.Core.Commands.System;
using Atlas.Core.Executor;
using Atlas.Core.Registry;
using Atlas.IA.Conversation;
using Atlas.IA.Gemini;
using System;
using System.Collections.Generic;
using System.Text;

namespace Atlas.IA.Services;

public class AtlasAIService
{
    public ConversationSession Session { get; }

    public AtlasInteractionService Interaction { get; }

    /// <param name="historyFilePath">Arquivo JSON do histórico de conversa.</param>
    /// <param name="confirmationProvider">
    /// Pergunta ao usuário antes de comandos de risco. Use
    /// <see cref="DenyAllConfirmationProvider"/> quando não houver usuário presente.
    /// </param>
    /// <param name="authorizationOptions">
    /// Política de autorização. Quando nula, usa <see cref="AuthorizationOptions.CreateDefault"/>.
    /// </param>
    public AtlasAIService(
        string historyFilePath,
        ICommandConfirmationProvider confirmationProvider,
        AuthorizationOptions? authorizationOptions = null)
    {
        ArgumentNullException.ThrowIfNull(confirmationProvider);

        var history =
            new JsonConversationHistory(historyFilePath);

        Session =
            new ConversationSession();

        var ai =
            new GeminiAtlasAI(history);

        var effectiveAuthorizationOptions =
            authorizationOptions ?? AuthorizationOptions.CreateDefault();

        var registry =
            new CommandRegistry();

        registry.Register(new OpenApplication());
        registry.Register(new Wait());
        registry.Register(new WriteText());
        registry.Register(new Click());
        registry.Register(new MoveMouse());
        registry.Register(new PressKey());
        registry.Register(new Hotkey());
        registry.Register(new ListFiles());
        registry.Register(new SearchFiles());
        registry.Register(new OpenFile());
        registry.Register(new CreateFolder());
        registry.Register(new RunScript(\n            effectiveAuthorizationOptions.AllowedScriptDirectories,\n            effectiveAuthorizationOptions.PythonExecutable,\n            effectiveAuthorizationOptions.AutoHotkeyExecutable));

        var authorizationService =
            new CommandAuthorizationService(
                confirmationProvider,
                effectiveAuthorizationOptions
            );

        // Toda execução passa pela autorização antes de chegar ao comando.
        var commandExecutor =
            new AuthorizingCommandExecutor(
                new CommandExecutor(registry),
                authorizationService
            );

        var planExecutor =
            new PlanExecutor(commandExecutor);

        var planBuilder =
            new PlanBuilder();

        Interaction =
            new AtlasInteractionService(
                ai,
                planBuilder,
                planExecutor
            );
    }
}
