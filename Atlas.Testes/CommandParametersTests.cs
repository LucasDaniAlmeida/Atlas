using Atlas.Core.Models;

namespace Atlas.Testes;

[TestClass]
public class CommandParametersTests
{
    [TestMethod]
    public void Get_retorna_valor_do_mesmo_tipo()
    {
        var parameters = new CommandParameters();
        parameters.Set("text", "olá");

        Assert.AreEqual("olá", parameters.Get<string>("text"));
    }

    [TestMethod]
    public void Get_retorna_padrao_quando_parametro_nao_existe()
    {
        var parameters = new CommandParameters();

        Assert.AreEqual(0, parameters.Get<int>("x"));
        Assert.IsNull(parameters.Get<string>("text"));
        Assert.IsFalse(parameters.Contains("x"));
    }

    [TestMethod]
    public void Get_converte_long_para_int_quando_cabe()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", 500L);

        Assert.AreEqual(500, parameters.Get<int>("x"));
    }

    [TestMethod]
    public void Get_converte_double_inteiro_para_int()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", 12.0);

        Assert.AreEqual(12, parameters.Get<int>("x"));
    }

    [TestMethod]
    public void Get_converte_texto_numerico_para_int()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", "500");

        Assert.AreEqual(500, parameters.Get<int>("x"));
    }

    [TestMethod]
    public void Get_converte_numero_para_texto()
    {
        var parameters = new CommandParameters();
        parameters.Set("text", 42);

        Assert.AreEqual("42", parameters.Get<string>("text"));
    }

    [TestMethod]
    public void TryGet_falha_quando_texto_nao_e_numero()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", "abc");

        Assert.IsFalse(parameters.TryGet<int>("x", out _));
    }

    [TestMethod]
    public void TryGet_falha_quando_numero_nao_cabe_em_int()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", 3_000_000_000L);

        Assert.IsFalse(parameters.TryGet<int>("x", out _));
    }

    [TestMethod]
    public void TryGet_falha_quando_valor_e_nulo()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", null!);

        Assert.IsTrue(parameters.Contains("x"));
        Assert.IsFalse(parameters.TryGet<int>("x", out _));
    }

    [TestMethod]
    public void TryGet_retorna_valor_quando_converte()
    {
        var parameters = new CommandParameters();
        parameters.Set("x", 300L);

        Assert.IsTrue(parameters.TryGet<int>("x", out var x));
        Assert.AreEqual(300, x);
    }
}
