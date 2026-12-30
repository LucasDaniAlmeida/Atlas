using Atlas.Core.Authorization;
using Atlas.Core.Executor;
using Atlas.Core.Models;
using Atlas.Core.Registry;
using Atlas.Testes.Fakes;

namespace Atlas.Testes;

[TestClass]
public class AuthorizingCommandExecutorTests
{
    [TestMethod]
    public async Task Comando_autorizado_e_repassado_ao_executor()
    {
        var inner = new FakeCommandExecutor(_ => new CommandResult { Success = true, Message = "feito" });
        var executor = new AuthorizingCommandExecutor(inner, new FakeAuthorizationService());

        var result = await executor.ExecuteAsync(TestRequests.Create("wait"));

        Assert.IsTrue(result.Success);
        Assert.AreEqual("feito", result.Message);
        Assert.AreEqual(1, inner.Requests.Count);
    }

    [TestMethod]
    public async Task Comando_negado_nao_chega_ao_executor()
    {
        var inner = new FakeCommandExecutor();
        var authorization = new FakeAuthorizationService
        {
            Handler = _ => new CommandAuthorizationResult(false, CommandRiskLevel.High, "negado pelo teste")
        };

        var executor = new AuthorizingCommandExecutor(inner, authorization);

        var result = await executor.ExecuteAsync(TestRequests.Create("hotkey"));

        Assert.IsFalse(result.Success);
        Assert.IsTrue(result.Message.Contains("negado pelo teste"));
        Assert.AreEqual(0, inner.Requests.Count);
    }

    [TestMethod]
    public async Task Falha_na_autorizacao_nao_executa_o_comando()
    {
        var inner = new FakeCommandExecutor();
        var authorization = new FakeAuthorizationService
        {
            Handler = _ => throw new InvalidOperationException("falha simulada")
        };

        var executor = new AuthorizingCommandExecutor(inner, authorization);

        var result = await executor.ExecuteAsync(TestRequests.Create("click"));

        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.Exception);
        Assert.AreEqual(0, inner.Requests.Count);
    }

    [TestMethod]
    public async Task Falha_ao_perguntar_ao_usuario_nao_executa_o_comando()
    {
        var open = new FakeCommand("open_application");
        var registry = new CommandRegistry();
        registry.Register(open);

        var confirmation = new FakeConfirmationProvider(answer: true)
        {
            ExceptionToThrow = new InvalidOperationException("entrada encerrada")
        };

        var executor = new AuthorizingCommandExecutor(
            new CommandExecutor(registry),
            new CommandAuthorizationService(confirmation, new AuthorizationOptions()));

        var result = await executor.ExecuteAsync(
            TestRequests.Create("open_application", ("application", "cmd.exe")));

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, open.ExecutionCount);
    }

    [TestMethod]
    public void Construtor_rejeita_argumentos_nulos()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => new AuthorizingCommandExecutor(null!, new FakeAuthorizationService()));

        Assert.ThrowsExactly<ArgumentNullException>(
            () => new AuthorizingCommandExecutor(new FakeCommandExecutor(), null!));
    }

    // ---------- fluxo completo: registro + autorização + plano ----------

    private static (PlanExecutor Plan, FakeCommand Wait, FakeCommand Open, FakeConfirmationProvider Confirmation)
        CreatePipeline(bool answer)
    {
        var wait = new FakeCommand("wait");
        var open = new FakeCommand("open_application");

        var registry = new CommandRegistry();
        registry.Register(wait);
        registry.Register(open);

        var confirmation = new FakeConfirmationProvider(answer);

        var executor = new AuthorizingCommandExecutor(
            new CommandExecutor(registry),
            new CommandAuthorizationService(confirmation, new AuthorizationOptions()));

        return (new PlanExecutor(executor), wait, open, confirmation);
    }

    [TestMethod]
    public async Task Plano_para_no_comando_recusado()
    {
        var (planExecutor, wait, open, confirmation) = CreatePipeline(answer: false);

        var plan = new ExecutionPlan
        {
            Commands =
            [
                TestRequests.Create("wait", ("milliseconds", 10)),
                TestRequests.Create("open_application", ("application", "cmd.exe")),
                TestRequests.Create("wait", ("milliseconds", 10))
            ]
        };

        var result = await planExecutor.ExecuteAsync(plan);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(2, result.Results.Count);
        Assert.AreEqual(1, wait.ExecutionCount);
        Assert.AreEqual(0, open.ExecutionCount);
        Assert.AreEqual(1, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Plano_executa_comando_de_risco_quando_confirmado()
    {
        var (planExecutor, _, open, confirmation) = CreatePipeline(answer: true);

        var plan = new ExecutionPlan
        {
            Commands = [TestRequests.Create("open_application", ("application", "cmd.exe"))]
        };

        var result = await planExecutor.ExecuteAsync(plan);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(1, open.ExecutionCount);
        Assert.AreEqual(1, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Aplicativo_confiavel_abre_sem_perguntar()
    {
        var (planExecutor, _, open, confirmation) = CreatePipeline(answer: false);

        var plan = new ExecutionPlan
        {
            Commands = [TestRequests.Create("open_application", ("application", "notepad.exe"))]
        };

        var result = await planExecutor.ExecuteAsync(plan);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(1, open.ExecutionCount);
        Assert.AreEqual(0, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Variacao_de_caixa_no_nome_do_comando_nao_burla_a_autorizacao()
    {
        var (planExecutor, _, open, confirmation) = CreatePipeline(answer: false);

        var plan = new ExecutionPlan
        {
            Commands = [TestRequests.Create("OPEN_APPLICATION", ("application", "cmd.exe"))]
        };

        var result = await planExecutor.ExecuteAsync(plan);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, open.ExecutionCount);
        Assert.AreEqual(1, confirmation.CallCount);
    }
}
