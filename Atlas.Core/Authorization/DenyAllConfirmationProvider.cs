using Atlas.Core.Authorization.Interfaces;

namespace Atlas.Core.Authorization;

/// <summary>
/// Nega toda confirmação. Use em execuções sem usuário presente (testes, serviços),
/// onde nenhum comando de risco deve ser executado.
/// </summary>
public sealed class DenyAllConfirmationProvider : ICommandConfirmationProvider
{
    public Task<bool> ConfirmAsync(
        string title,
        string details,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}
