using System.Diagnostics;
using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.Files;

public sealed class OpenFile : ICommand
{
    // Extensões que podem iniciar programas, scripts ou atalhos em vez de abrir documentos.
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".psd1",
        ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta", ".py", ".ahk",
        ".scr", ".msi", ".msp", ".cpl", ".dll", ".lnk", ".url",
        ".jar", ".appref-ms"
    };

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

        var extension = Path.GetExtension(path);

        if (BlockedExtensions.Contains(extension))
        {
            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = $"A abertura de arquivos executáveis, scripts ou atalhos não é permitida pelo comando open_file: '{extension}'."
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
