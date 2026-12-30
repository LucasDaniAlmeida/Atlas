using System.Text.Json;
using Atlas.IA.Models;
using Atlas.IA.Services;

namespace Atlas.Testes;

[TestClass]
public class PlanBuilderTests
{
    private static JsonElement Json(string raw)
    {
        using var document = JsonDocument.Parse(raw);

        return document.RootElement.Clone();
    }

    private static AICommand Command(string name, params (string Key, string RawJson)[] parameters)
    {
        var command = new AICommand { CommandName = name };

        foreach (var (key, rawJson) in parameters)
            command.Parameters[key] = Json(rawJson);

        return command;
    }

    [TestMethod]
    public void Build_sem_comandos_retorna_plano_vazio()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>());

        Assert.AreEqual(0, plan.Commands.Count);
    }

    [TestMethod]
    public void Build_preserva_nome_e_ordem_dos_comandos()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("open_application", ("application", "\"notepad.exe\"")),
            Command("wait", ("milliseconds", "1000")),
            Command("write_text", ("text", "\"Olá\""))
        });

        Assert.AreEqual(3, plan.Commands.Count);
        Assert.AreEqual("open_application", plan.Commands[0].commandName);
        Assert.AreEqual("wait", plan.Commands[1].commandName);
        Assert.AreEqual("write_text", plan.Commands[2].commandName);
    }

    [TestMethod]
    public void Build_converte_string()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("write_text", ("text", "\"Olá, Atlas\""))
        });

        Assert.AreEqual("Olá, Atlas", plan.Commands[0].Parameters.Get<string>("text"));
    }

    [TestMethod]
    public void Build_converte_inteiro_pequeno_para_int()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("click", ("x", "500"))
        });

        var value = plan.Commands[0].Parameters.Get<object>("x");

        Assert.IsInstanceOfType<int>(value);
        Assert.AreEqual(500, (int)value!);
    }

    [TestMethod]
    public void Build_converte_inteiro_grande_para_long()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("wait", ("milliseconds", "3000000000"))
        });

        var value = plan.Commands[0].Parameters.Get<object>("milliseconds");

        Assert.IsInstanceOfType<long>(value);
        Assert.AreEqual(3_000_000_000L, (long)value!);
    }

    [TestMethod]
    public void Build_converte_decimal_para_double()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("x", ("valor", "1.5"))
        });

        var value = plan.Commands[0].Parameters.Get<object>("valor");

        Assert.IsInstanceOfType<double>(value);
        Assert.AreEqual(1.5, (double)value!);
    }

    [TestMethod]
    public void Build_converte_booleanos()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("x", ("ligado", "true"), ("desligado", "false"))
        });

        Assert.IsTrue(plan.Commands[0].Parameters.Get<bool>("ligado"));
        Assert.IsFalse(plan.Commands[0].Parameters.Get<bool>("desligado"));
    }

    [TestMethod]
    public void Build_converte_array_de_strings_para_argumentos()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("run_script", ("arguments", "[\"um\",\"dois\"]"))
        });

        var arguments = plan.Commands[0].Parameters.Get<string[]>("arguments");

        CollectionAssert.AreEqual(new[] { "um", "dois" }, arguments);
    }

    [TestMethod]
    public void Build_mantem_parametro_nulo_como_nulo()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("x", ("valor", "null"))
        });

        Assert.IsTrue(plan.Commands[0].Parameters.Contains("valor"));
        Assert.IsNull(plan.Commands[0].Parameters.Get<object>("valor"));
    }

    [TestMethod]
    public void Build_usa_texto_bruto_para_objetos()
    {
        var plan = new PlanBuilder().Build(new List<AICommand>
        {
            Command("x", ("valor", "{\"a\":1}"))
        });

        Assert.AreEqual("{\"a\":1}", plan.Commands[0].Parameters.Get<string>("valor"));
    }
}
