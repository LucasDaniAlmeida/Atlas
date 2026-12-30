using System.Diagnostics;
using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.Files;

public sealed class OpenFile : ICommand
{
    public string CommandName => "open_file";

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

        if (!File.Exists(path))
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = $"O arquivo '{path}' não foi encontrado."
            });
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });

            return Task.FromResult(new CommandResult
            {
                Success = true,
                Message = $"Solicitada a abertura do arquivo '{path}' no aplicativo padrão."
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException or ArgumentException)
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = $"Não foi possível abrir o arquivo '{path}'.",
                Exception = ex
            });
        }
    }
}
