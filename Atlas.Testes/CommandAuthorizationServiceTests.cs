using Atlas.Core.Authorization;
using Atlas.Testes.Fakes;

namespace Atlas.Testes;

[TestClass]
public class CommandAuthorizationServiceTests
{
    private static AuthorizationOptions Options(CommandRiskLevel threshold = CommandRiskLevel.High) =>
        new()
        {
            ConfirmationThreshold = threshold,
            ScreenBoundsProvider = () => new ScreenBounds(0, 0, 1920, 1080)
        };

    [TestMethod]
    public async Task Risco_baixo_e_autorizado_sem_perguntar()
    {
        var confirmation = new FakeConfirmationProvider(answer: false);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("open_application", ("application", "notepad.exe")));

        Assert.IsTrue(result.IsAuthorized);
        Assert.AreEqual(CommandRiskLevel.Low, result.RiskLevel);
        Assert.AreEqual(0, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Risco_medio_nao_pergunta_com_limite_padrao()
    {
        var confirmation = new FakeConfirmationProvider(answer: false);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("click", ("x", 10), ("y", 10)));

        Assert.IsTrue(result.IsAuthorized);
        Assert.AreEqual(0, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Risco_medio_pergunta_quando_limite_e_medio()
    {
        var confirmation = new FakeConfirmationProvider(answer: false);
        var service = new CommandAuthorizationService(
            confirmation, Options(CommandRiskLevel.Medium));

        var result = await service.AuthorizeAsync(
            TestRequests.Create("click", ("x", 10), ("y", 10)));

        Assert.IsFalse(result.IsAuthorized);
        Assert.AreEqual(1, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Risco_alto_confirmado_e_autorizado()
    {
        var confirmation = new FakeConfirmationProvider(answer: true);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("open_application", ("application", "cmd.exe")));

        Assert.IsTrue(result.IsAuthorized);
        Assert.AreEqual(CommandRiskLevel.High, result.RiskLevel);
        Assert.AreEqual(1, confirmation.CallCount);
        Assert.IsTrue(confirmation.LastDetails!.Contains("cmd.exe"));
        Assert.IsFalse(string.IsNullOrWhiteSpace(confirmation.LastTitle));
    }

    [TestMethod]
    public async Task Risco_alto_recusado_nao_e_autorizado()
    {
        var confirmation = new FakeConfirmationProvider(answer: false);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("hotkey", ("keys", "ALT+F4")));

        Assert.IsFalse(result.IsAuthorized);
        Assert.AreEqual(1, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Pedido_invalido_e_recusado_sem_perguntar()
    {
        var confirmation = new FakeConfirmationProvider(answer: true);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("hotkey", ("keys", "%{F4}")));

        Assert.IsFalse(result.IsAuthorized);
        Assert.AreEqual(0, confirmation.CallCount);
    }

    [TestMethod]
    public async Task Comando_desconhecido_exige_confirmacao()
    {
        var confirmation = new FakeConfirmationProvider(answer: false);
        var service = new CommandAuthorizationService(confirmation, Options());

        var result = await service.AuthorizeAsync(TestRequests.Create("format_disk"));

        Assert.IsFalse(result.IsAuthorized);
        Assert.AreEqual(1, confirmation.CallCount);
    }

    [TestMethod]
    public async Task DenyAll_nunca_autoriza_comandos_de_risco()
    {
        var service = new CommandAuthorizationService(
            new DenyAllConfirmationProvider(), Options());

        var result = await service.AuthorizeAsync(
            TestRequests.Create("open_application", ("application", "cmd.exe")));

        Assert.IsFalse(result.IsAuthorized);
    }

    [TestMethod]
    public async Task Pedido_nulo_lanca_excecao()
    {
        var service = new CommandAuthorizationService(
            new FakeConfirmationProvider(answer: true), Options());

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => service.AuthorizeAsync(null!));
    }
}
