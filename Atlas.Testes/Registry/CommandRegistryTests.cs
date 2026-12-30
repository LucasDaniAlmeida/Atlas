using Atlas.Core.Registry;
using Atlas.Testes.Fakes;

namespace Atlas.Testes.Registry;

[TestClass]
public class CommandRegistryTests
{
    [TestMethod]
    public void Register_permite_encontrar_o_comando()
    {
        var registry = new CommandRegistry();
        var command = new FakeCommand("wait");

        registry.Register(command);

        Assert.IsTrue(registry.TryGet("wait", out var found));
        Assert.AreSame(command, found);
    }

    [TestMethod]
    public void TryGet_ignora_maiusculas_e_minusculas()
    {
        var registry = new CommandRegistry();
        registry.Register(new FakeCommand("open_application"));

        Assert.IsTrue(registry.TryGet("OPEN_APPLICATION", out _));
        Assert.IsTrue(registry.TryGet("Open_Application", out _));
    }

    [TestMethod]
    public void TryGet_retorna_falso_para_comando_desconhecido()
    {
        var registry = new CommandRegistry();

        Assert.IsFalse(registry.TryGet("nao_existe", out var found));
        Assert.IsNull(found);
    }

    [TestMethod]
    public void Register_comando_duplicado_lanca_excecao()
    {
        var registry = new CommandRegistry();
        registry.Register(new FakeCommand("wait"));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Register(new FakeCommand("WAIT")));
    }

    [TestMethod]
    public void Register_nome_vazio_lanca_excecao()
    {
        var registry = new CommandRegistry();

        Assert.ThrowsExactly<ArgumentException>(
            () => registry.Register(new FakeCommand("")));
    }

    [TestMethod]
    public void Register_comando_nulo_lanca_excecao()
    {
        var registry = new CommandRegistry();

        Assert.ThrowsExactly<ArgumentNullException>(
            () => registry.Register(null!));
    }
}
