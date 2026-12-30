using Atlas.Core.Commands.System;
using Atlas.Core.Models;

namespace Atlas.Testes;

[TestClass]
public class RunScriptTests
{
    [TestMethod]
    public async Task RunScript_recusa_script_fora_da_pasta_autorizada()
    {
        var root = Path.Combine(Path.GetTempPath(), "AtlasRunScriptTests", Guid.NewGuid().ToString("N"));
        var allowed = Path.Combine(root, "permitidos");
        var outside = Path.Combine(root, "fora");
        Directory.CreateDirectory(allowed);
        Directory.CreateDirectory(outside);
        var script = Path.Combine(outside, "script.py");
        File.WriteAllText(script, "print('nao deve executar')");

        try
        {
            var command = new RunScript([allowed]);
            var result = await command.ExecuteAsync(Request(script));

            Assert.IsFalse(result.Success);
            StringAssert.Contains(result.Message, "fora dos diretórios autorizados");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task RunScript_recusa_extensao_nao_suportada()
    {
        var root = Path.Combine(Path.GetTempPath(), "AtlasRunScriptTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var script = Path.Combine(root, "script.ps1");
        File.WriteAllText(script, "Write-Output 'nao deve executar'");

        try
        {
            var command = new RunScript([root]);
            var result = await command.ExecuteAsync(Request(script));

            Assert.IsFalse(result.Success);
            StringAssert.Contains(result.Message, "Apenas scripts .py e .ahk");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static CommandRequest Request(string path)
    {
        var request = new CommandRequest { commandName = "run_script" };
        request.Parameters.Set("path", path);
        return request;
    }
}
