using Atlas.Core.Authorization;
using Atlas.Core.Authorization.Interfaces;
using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Executor;
using Atlas.Core.Models;

namespace Atlas.Testes.Fakes;

/// <summary>Comando falso: não toca no Windows, apenas conta execuções.</summary>
internal sealed class FakeCommand : ICommand
{
    private readonly Func<CommandRequest, CommandResult> _handler;

    public FakeCommand(string name, Func<CommandRequest, CommandResult>? handler = null)
    {
        CommandName = name;
        _handler = handler ?? (_ => new CommandResult { Success = true, Message = "ok" });
    }

    public string CommandName { get; }

    public int ExecutionCount { get; private set; }

    public Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ExecutionCount++;

        return Task.FromResult(_handler(request));
    }
}

/// <summary>Confirmação falsa: responde o valor configurado e registra as chamadas.</summary>
internal sealed class FakeConfirmationProvider(bool answer) : ICommandConfirmationProvider
{
    public int CallCount { get; private set; }

    public string? LastTitle { get; private set; }

    public string? LastDetails { get; private set; }

    public Exception? ExceptionToThrow { get; init; }

    public Task<bool> ConfirmAsync(
        string title,
        string details,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastTitle = title;
        LastDetails = details;

        if (ExceptionToThrow is not null)
            throw ExceptionToThrow;

        return Task.FromResult(answer);
    }
}

/// <summary>Executor falso: registra os pedidos recebidos.</summary>
internal sealed class FakeCommandExecutor : ICommandExecutor
{
    private readonly Func<CommandRequest, CommandResult> _handler;

    public FakeCommandExecutor(Func<CommandRequest, CommandResult>? handler = null)
    {
        _handler = handler ?? (_ => new CommandResult { Success = true, Message = "ok" });
    }

    public List<CommandRequest> Requests { get; } = [];

    public Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        Requests.Add(request);

        return Task.FromResult(_handler(request));
    }
}

/// <summary>Serviço de autorização falso com decisão configurável.</summary>
internal sealed class FakeAuthorizationService : ICommandAuthorizationService
{
    public Func<CommandRequest, CommandAuthorizationResult> Handler { get; init; } =
        _ => new CommandAuthorizationResult(true, CommandRiskLevel.Low, "ok");

    public Task<CommandAuthorizationResult> AuthorizeAsync(
        CommandRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Handler(request));
    }
}

internal static class TestRequests
{
    public static CommandRequest Create(
        string commandName,
        params (string Key, object Value)[] parameters)
    {
        var request = new CommandRequest { commandName = commandName };

        foreach (var (key, value) in parameters)
            request.Parameters.Set(key, value);

        return request;
    }
}
