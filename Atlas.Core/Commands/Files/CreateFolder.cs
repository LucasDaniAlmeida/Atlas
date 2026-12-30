using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.Files;

public sealed class CreateFolder : ICommand
{
    public string CommandName => "create_folder";

    public Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Parameters.TryGet<string>("path", out var path) ||
            string.IsNullOrWhiteSpace(path))
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = "O parâmetro 'path' é obrigatório."
            });
        }

        try
        {
            var alreadyExisted = Directory.Exists(path);
            Directory.CreateDirectory(path);

            return Task.FromResult(new CommandResult
            {
                Success = true,
                Message = alreadyExisted
                    ? $"A pasta '{path}' já existia."
                    : $"Pasta '{path}' criada com sucesso."
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = $"Não foi possível criar a pasta '{path}'.",
                Exception = ex
            });
        }
    }
}
