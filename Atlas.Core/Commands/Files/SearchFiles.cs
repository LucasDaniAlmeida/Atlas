using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.Files;

public sealed class SearchFiles : ICommand
{
    private const int MaxResults = 100;

    public string CommandName => "search_files";

    public Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Parameters.TryGet<string>("directory", out var directory) ||
            string.IsNullOrWhiteSpace(directory))
        {
            return Task.FromResult(Failure("O parâmetro 'directory' é obrigatório."));
        }

        if (!request.Parameters.TryGet<string>("search_term", out var searchTerm) ||
            string.IsNullOrWhiteSpace(searchTerm))
        {
            return Task.FromResult(Failure("O parâmetro 'search_term' é obrigatório."));
        }

        var recursive = request.Parameters.TryGet<bool>("recursive", out var value) && value;

        try
        {
            if (!Directory.Exists(directory))
                return Task.FromResult(Failure($"A pasta '{directory}' não foi encontrada."));

            var options = new EnumerationOptions
            {
                RecurseSubdirectories = recursive,
                IgnoreInaccessible = true,
                ReturnSpecialDirectories = false,
                AttributesToSkip = FileAttributes.ReparsePoint,
                MaxRecursionDepth = recursive ? 10 : 1
            };

            var results = Directory
                .EnumerateFiles(directory, "*", options)
                .Where(path => Path.GetFileName(path).Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .Take(MaxResults + 1)
                .ToArray();

            var truncated = results.Length > MaxResults;
            var visibleResults = results.Take(MaxResults).ToArray();

            var message = visibleResults.Length == 0
                ? $"Nenhum arquivo contendo '{searchTerm}' foi encontrado em '{directory}'."
                : $"Arquivos encontrados:{Environment.NewLine}" +
                  string.Join(Environment.NewLine, visibleResults);

            if (truncated)
                message += $"{Environment.NewLine}... resultados limitados a {MaxResults} arquivos.";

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
                Message = $"Não foi possível pesquisar arquivos em '{directory}'.",
                Exception = ex
            });
        }
    }

    private static CommandResult Failure(string message) =>
        new() { Success = false, Message = message };
}
