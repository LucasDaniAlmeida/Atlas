using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.Files;

public sealed class ListFiles : ICommand
{
    private const int MaxResults = 100;

    public string CommandName => "list_files";

    public Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Parameters.TryGet<string>("directory", out var directory) ||
            string.IsNullOrWhiteSpace(directory))
        {
            return Task.FromResult(Failure("O parâmetro 'directory' é obrigatório."));
        }

        try
        {
            if (!Directory.Exists(directory))
                return Task.FromResult(Failure($"A pasta '{directory}' não foi encontrada."));

            var entries = Directory
                .EnumerateFileSystemEntries(directory)
                .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                .Take(MaxResults + 1)
                .ToArray();

            var truncated = entries.Length > MaxResults;
            var visibleEntries = entries.Take(MaxResults);

            var lines = visibleEntries.Select(path =>
                $"{(Directory.Exists(path) ? "[PASTA]" : "[ARQUIVO]")} {Path.GetFileName(path)}");

            var message = entries.Length == 0
                ? $"A pasta '{directory}' está vazia."
                : $"Conteúdo de '{directory}':{Environment.NewLine}" +
                  string.Join(Environment.NewLine, lines);

            if (truncated)
                message += $"{Environment.NewLine}... lista limitada aos primeiros {MaxResults} itens.";

            return Task.FromResult(new CommandResult
            {
                Success = true,
                Message = message
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = $"Não foi possível listar a pasta '{directory}'.",
                Exception = ex
            });
        }
    }

    private static CommandResult Failure(string message) =>
        new() { Success = false, Message = message };
}
