using Atlas.Core.Executor;
using Atlas.Core.Models;
using Atlas.Testes.Fakes;

namespace Atlas.Testes;

[TestClass]
public class PlanExecutorTests
{
    [TestMethod]
    public async Task ExecuteAsync_plano_vazio_tem_sucesso()
    {
        var executor = new PlanExecutor(new FakeCommandExecutor());

        var result = await executor.ExecuteAsync(new ExecutionPlan());

        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, result.Results.Count);
    }

    [TestMethod]
    public async Task ExecuteAsync_executa_todos_os_comandos_em_ordem()
    {
        var fake = new FakeCommandExecutor();
        var executor = new PlanExecutor(fake);

        var plan = new ExecutionPlan
        {
            Commands =
            [
                TestRequests.Create("primeiro"),
                TestRequests.Create("segundo"),
                TestRequests.Create("terceiro")
            ]
        };

        var result = await executor.ExecuteAsync(plan);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(3, result.Results.Count);
        CollectionAssert.AreEqual(
            new[] { "primeiro", "segundo", "terceiro" },
            fake.Requests.Select(r => r.commandName).ToArray());
    }

    [TestMethod]
    public async Task ExecuteAsync_para_no_primeiro_erro()
    {
        var fake = new FakeCommandExecutor(request => new CommandResult
        {
            Success = request.commandName != "falha",
            Message = request.commandName
        });

        var executor = new PlanExecutor(fake);

        var plan = new ExecutionPlan
        {
            Commands =
            [
                TestRequests.Create("ok"),
                TestRequests.Create("falha"),
                TestRequests.Create("nao_deve_executar")
            ]
        };

        var result = await executor.ExecuteAsync(plan);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(2, result.Results.Count);
        Assert.AreEqual(2, fake.Requests.Count);
        Assert.IsTrue(result.Message.Contains("falha"));
    }

    [TestMethod]
    public async Task ExecuteAsync_plano_nulo_lanca_excecao()
    {
        var executor = new PlanExecutor(new FakeCommandExecutor());

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => executor.ExecuteAsync(null!));
    }
    [TestMethod]
    public async Task ExecuteAsync_disponibiliza_resultado_anterior_no_contexto()
    {
        var fake = new ResultSharingCommandExecutor();
        var executor = new PlanExecutor(fake);

        var plan = new ExecutionPlan
        {
            Commands =
            [
                TestRequests.Create("search_work_order"),
                TestRequests.Create("generate_letter")
            ]
        };

        var result = await executor.ExecuteAsync(plan);

        Assert.IsTrue(result.Success);
        Assert.IsTrue(fake.SecondCommandReceivedPreviousData);
    }

    private sealed class ResultSharingCommandExecutor : ICommandExecutor
    {
        public bool SecondCommandReceivedPreviousData { get; private set; }

        public Task<CommandResult> ExecuteAsync(CommandRequest request)
        {
            if (request.commandName == "search_work_order")
            {
                return Task.FromResult(new CommandResult
                {
                    Success = true,
                    Message = "OS encontrada.",
                    Data = "dados da OS"
                });
            }

            if (request.commandName == "generate_letter")
            {
                SecondCommandReceivedPreviousData =
                    request.Context.TryGetResult("search_work_order", out var previous) &&
                    Equals(previous?.Data, "dados da OS");

                return Task.FromResult(new CommandResult
                {
                    Success = SecondCommandReceivedPreviousData,
                    Message = "Carta processada."
                });
            }

            return Task.FromResult(new CommandResult
            {
                Success = false,
                Message = "Comando inesperado."
            });
        }
    }

}
