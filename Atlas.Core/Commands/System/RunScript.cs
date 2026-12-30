using System.Diagnostics;
using Atlas.Core.Authorization;
using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.System;

public sealed class RunScript : ICommand
{
    private const int DefaultTimeoutSeconds = 30;
    private const int MaxTimeoutSeconds = 300;
    private const int MaxOutputLength = 4000;

    private readonly IReadOnlyList<string> _allowedDirectories;
    private readonly string _pythonExecutable;
    private readonly string _autoHotkeyExecutable;

    public RunScript(
        IEnumerable<string> allowedDirectories,
        string pythonExecutable = "python",
        string autoHotkeyExecutable = "AutoHotkey.exe")
    {
        ArgumentNullException.ThrowIfNull(allowedDirectories);
        _allowedDirectories = allowedDirectories.ToArray();
        _pythonExecutable = pythonExecutable;
        _autoHotkeyExecutable = autoHotkeyExecutable;
    }

    public string CommandName => "run_script";

    public async Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Parameters.TryGet<string>("path", out var path) ||
            string.IsNullOrWhiteSpace(path))
            return Failure("O parâmetro 'path' é obrigatório.");

        if (!ScriptPathPolicy.TryValidate(path, _allowedDirectories, out var fullPath, out var reason))
            return Failure(reason);

        var arguments = Array.Empty<string>();
        if (request.Parameters.Contains("arguments"))
        {
            if (!request.Parameters.TryGet<string[]>("arguments", out var suppliedArguments) ||
                suppliedArguments is null)
                return Failure("O parâmetro 'arguments' deve ser uma lista de textos.");

            arguments = suppliedArguments;
        }

        var timeoutSeconds = DefaultTimeoutSeconds;
        if (request.Parameters.Contains("timeout_seconds") &&
            (!request.Parameters.TryGet<int>("timeout_seconds", out timeoutSeconds) ||
             timeoutSeconds is < 1 or > MaxTimeoutSeconds))
            return Failure($"'timeout_seconds' deve estar entre 1 e {MaxTimeoutSeconds}.");

        var isPython = Path.GetExtension(fullPath).Equals(".py", StringComparison.OrdinalIgnoreCase);
        var startInfo = new ProcessStartInfo
        {
            FileName = isPython ? _pythonExecutable : _autoHotkeyExecutable,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(fullPath)!
        };

        startInfo.ArgumentList.Add(fullPath);
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo };

        try
        {
            if (!process.Start())
                return Failure("Não foi possível iniciar o interpretador do script.");

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }

                await process.WaitForExitAsync();
                await Task.WhenAll(stdoutTask, stderrTask);
                return Failure($"Execução interrompida: limite de {timeoutSeconds} segundos excedido.");
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            var output = CombineOutput(stdout, stderr);

            return new CommandResult
            {
                Success = process.ExitCode == 0,
                Message = $"Script finalizado com código {process.ExitCode}." +
                          (string.IsNullOrWhiteSpace(output) ? string.Empty : Environment.NewLine + output)
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            return new CommandResult
            {
                Success = false,
                Message = "Não foi possível executar o script. Verifique se o interpretador está instalado e disponível no PATH.",
                Exception = ex
            };
        }
    }

    private static string CombineOutput(string stdout, string stderr)
    {
        var combined = string.Join(
            Environment.NewLine,
            new[] { stdout.Trim(), string.IsNullOrWhiteSpace(stderr) ? string.Empty : "ERROS:" + Environment.NewLine + stderr.Trim() }
                .Where(value => !string.IsNullOrWhiteSpace(value)));

        return combined.Length <= MaxOutputLength
            ? combined
            : combined[..MaxOutputLength] + Environment.NewLine + "[saída truncada]";
    }

    private static CommandResult Failure(string message) =>
        new() { Success = false, Message = message };
}
