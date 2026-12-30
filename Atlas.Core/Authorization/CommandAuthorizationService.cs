using Atlas.Core.Authorization.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Authorization;

/// <summary>
/// Decide se um comando pode ser executado: valida e classifica o risco e,
/// quando o risco atinge <see cref="AuthorizationOptions.ConfirmationThreshold"/>,
/// pede confirmação ao usuário por meio de <see cref="ICommandConfirmationProvider"/>.
/// </summary>
public sealed class CommandAuthorizationService : ICommandAuthorizationService
{
    private readonly CommandRiskClassifier _classifier;
    private readonly ICommandConfirmationProvider _confirmation;
    private readonly AuthorizationOptions _options;

    public CommandAuthorizationService(
        ICommandConfirmationProvider confirmation,
        AuthorizationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(confirmation);

        _confirmation = confirmation;
        _options = options ?? AuthorizationOptions.CreateDefault();
        _classifier = new CommandRiskClassifier(_options);
    }

    public async Task<CommandAuthorizationResult> AuthorizeAsync(
        CommandRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        var assessment = _classifier.Assess(request);

        if (assessment.DenialReason is { } reason)
        {
            return new CommandAuthorizationResult(
                false,
                assessment.Risk,
                reason);
        }

        if (assessment.Risk < _options.ConfirmationThreshold)
        {
            return new CommandAuthorizationResult(
                true,
                assessment.Risk,
                "Autorizado automaticamente.");
        }

        var confirmed = await _confirmation.ConfirmAsync(
            $"Ação de risco {RiskLabel(assessment.Risk)} solicitada pelo Atlas",
            assessment.Description,
            cancellationToken);

        return confirmed
            ? new CommandAuthorizationResult(true, assessment.Risk, "Confirmado pelo usuário.")
            : new CommandAuthorizationResult(false, assessment.Risk, "O usuário não autorizou a execução.");
    }

    private static string RiskLabel(CommandRiskLevel risk) => risk switch
    {
        CommandRiskLevel.Low => "baixo",
        CommandRiskLevel.Medium => "médio",
        _ => "alto"
    };
}
