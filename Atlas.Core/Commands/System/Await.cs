using System;
using System.Collections.Generic;
using System.Text;
using Atlas.Core.Commands.Interfaces;
using Atlas.Core.Models;

namespace Atlas.Core.Commands.System;

public class Wait : ICommand
{
    public string CommandName => "wait";

    public async Task<CommandResult> ExecuteAsync(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Get<int> nunca retornava null (devolvia 0 quando o parâmetro faltava),
        // então a validação antiga não funcionava. TryGet detecta ausência e valor inválido.
        if (!request.Parameters.TryGet<int>("milliseconds", out var milliseconds))
        {
            return new CommandResult
            {
                Success = false,
                Message = "O parâmetro 'milliseconds' não foi informado ou não é um número inteiro."
            };
        }

        if (milliseconds < 0)
        {
            return new CommandResult
            {
                Success = false,
                Message = "O parâmetro 'milliseconds' não pode ser negativo."
            };
        }

        try
        {
            await Task.Delay(milliseconds);

            return new CommandResult
            {
                Success = true,
                Message = $"Aguardados {milliseconds} ms."
            };
        }
        catch (Exception ex)
        {
            return new CommandResult
            {
                Success = false,
                Message = "Erro durante a espera.",
                Exception = ex
            };
        }
    }
}
