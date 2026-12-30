namespace Atlas.Core.Authorization;

/// <summary>
/// Resultado da análise de um comando: nível de risco, descrição legível
/// para o usuário e, se o comando for inválido, o motivo da recusa.
/// </summary>
public sealed record CommandRiskAssessment(
    CommandRiskLevel Risk,
    string Description,
    string? DenialReason = null)
{
    public bool IsDenied => DenialReason is not null;
}
