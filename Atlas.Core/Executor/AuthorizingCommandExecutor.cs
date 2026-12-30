using Atlas.Core.Authorization;
using Atlas.Core.Authorization.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Executor;

/// <summary>
/// Decorator de <see cref="ICommandExecutor"/> que consulta o serviço de autorização
/// antes de cada comando. Se a autorização for negada ou falhar, o comando não é executado
/// (falha fechada) e o resultado informa o motivo.
/// </summary>
public class AuthorizingCommandExecutor : ICommandExecutor
{
    private readonly ICommandExecutor _inner;
    private readonly ICommandAuthorizationService _authorization;

    public AuthorizingCommandExecutor(
        ICommandExecutor inner,
        ICommandAuthorizationService authorization)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(authorization);

        _inner = inner;
        _authorization = authorization;
    }

    public async Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        CommandAuthorizationResult decision;

        try
        {
            decision = await _authorization.AuthorizeAsync(request);
        }
        catch (Exception ex)
        {
            return new CommandResult
            {
                Success = false,
                Message = $"Não foi possível autorizar o comando '{request.commandName}'. Ele não foi executado.",
                Exception = ex
            };
        }

        if (!decision.IsAuthorized)
        {
            return new CommandResult
            {
                Success = false,
                Message = $"O comando '{request.commandName}' não foi executado: {decision.Message}"
            };
        }

        return await _inner.ExecuteAsync(request);
    }
}
