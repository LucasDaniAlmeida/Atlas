using Atlas.Core.Commands.Files;
using Atlas.Core.Models;

namespace Atlas.Testes;

[TestClass]
public class FileCommandsTests
{
    private string _tempDirectory = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "AtlasTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_tempDirectory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDirectory))
            Directory.Delete(_tempDirectory, recursive: true);
    }

    [TestMethod]
    public async Task ListFiles_retorna_arquivos_e_pastas()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "relatorio.xlsx"), "conteudo");
        Directory.CreateDirectory(Path.Combine(_tempDirectory, "Documentos"));

        var request = Request("list_files", ("directory", _tempDirectory));
        var result = await new ListFiles().ExecuteAsync(request);

        Assert.IsTrue(result.Success);
        StringAssert.Contains(result.Message, "relatorio.xlsx");
        StringAssert.Contains(result.Message, "Documentos");
    }

    [TestMethod]
    public async Task SearchFiles_encontra_arquivo_sem_buscar_subpastas_por_padrao()
    {
        File.WriteAllText(Path.Combine(_tempDirectory, "relatorio.xlsx"), "conteudo");

        var nested = Path.Combine(_tempDirectory, "Subpasta");
        Directory.CreateDirectory(nested);
        File.WriteAllText(Path.Combine(nested, "relatorio-antigo.xlsx"), "conteudo");

        var request = Request(
            "search_files",
            ("directory", _tempDirectory),
            ("search_term", "RELATORIO"));

        var result = await new SearchFiles().ExecuteAsync(request);

        Assert.IsTrue(result.Success);
        StringAssert.Contains(result.Message, "relatorio.xlsx");
        Assert.IsFalse(result.Message.Contains("relatorio-antigo.xlsx", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task SearchFiles_pode_pesquisar_em_subpastas()
    {
        var nested = Path.Combine(_tempDirectory, "Subpasta");
        Directory.CreateDirectory(nested);
        var expectedPath = Path.Combine(nested, "relatorio-antigo.xlsx");
        File.WriteAllText(expectedPath, "conteudo");

        var request = Request(
            "search_files",
            ("directory", _tempDirectory),
            ("search_term", "relatorio"),
            ("recursive", true));

        var result = await new SearchFiles().ExecuteAsync(request);

        Assert.IsTrue(result.Success);
        StringAssert.Contains(result.Message, expectedPath);
    }

    [TestMethod]
    public async Task CreateFolder_cria_diretorios_intermediarios()
    {
        var target = Path.Combine(_tempDirectory, "Relatorios", "2027");

        var result = await new CreateFolder().ExecuteAsync(
            Request("create_folder", ("path", target)));

        Assert.IsTrue(result.Success);
        Assert.IsTrue(Directory.Exists(target));
    }

    [TestMethod]
    public async Task OpenFile_recusa_arquivo_inexistente()
    {
        var missing = Path.Combine(_tempDirectory, "nao-existe.pdf");

        var result = await new OpenFile().ExecuteAsync(
            Request("open_file", ("path", missing)));

        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Message, "não foi encontrado");
    }

    [TestMethod]
    [DataRow("programa.exe")]
    [DataRow("script.ps1")]
    [DataRow("script.bat")]
    [DataRow("atalho.lnk")]
    [DataRow("atalho.url")]
    [DataRow("script.py")]
    [DataRow("script.ahk")]
    public async Task OpenFile_bloqueia_arquivos_executaveis_scripts_e_atalhos(string fileName)
    {
        var path = Path.Combine(_tempDirectory, fileName);
        File.WriteAllText(path, "conteudo");

        var result = await new OpenFile().ExecuteAsync(
            Request("open_file", ("path", path)));

        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Message, "não é permitida");
    }

    [TestMethod]
    public async Task Comandos_recusam_parametros_obrigatorios_ausentes()
    {
        Assert.IsFalse((await new ListFiles().ExecuteAsync(Request("list_files"))).Success);
        Assert.IsFalse((await new SearchFiles().ExecuteAsync(Request("search_files"))).Success);
        Assert.IsFalse((await new OpenFile().ExecuteAsync(Request("open_file"))).Success);
        Assert.IsFalse((await new CreateFolder().ExecuteAsync(Request("create_folder"))).Success);
    }

    private static CommandRequest Request(
        string commandName,
        params (string Key, object Value)[] parameters)
    {
        var request = new CommandRequest { commandName = commandName };

        foreach (var (key, value) in parameters)
            request.Parameters.Set(key, value);

        return request;
    }
}
