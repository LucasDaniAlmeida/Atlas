using Atlas.Core.Authorization.Interfaces;

namespace Atlas.App;

/// <summary>
/// Pede a confirmação do usuário no console. O padrão é NÃO permitir:
/// somente "s" ou "sim" autorizam; qualquer outra resposta (ou entrada encerrada) nega.
/// </summary>
public sealed class ConsoleConfirmationProvider : ICommandConfirmationProvider
{
    public Task<bool> ConfirmAsync(
        string title,
        string details,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Console.WriteLine();
        Console.WriteLine($"[Confirmação] {title}");
        Console.WriteLine($"  {details}");
        Console.Write("  Permitir? [s/N] ");

        var answer = Console.ReadLine()?.Trim();

        var confirmed =
            string.Equals(answer, "s", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(answer, "sim", StringComparison.OrdinalIgnoreCase);

        Console.WriteLine();

        return Task.FromResult(confirmed);
    }
}
