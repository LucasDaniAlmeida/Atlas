using System.Windows.Forms;

namespace Atlas.Core.Authorization;

/// <summary>
/// Configuração da política de autorização de comandos.
/// </summary>
public sealed class AuthorizationOptions
{
    private static readonly string[] DefaultTrustedApplications =
    [
        "notepad", "notepad.exe",
        "calc", "calc.exe",
        "mspaint", "mspaint.exe",
        "explorer", "explorer.exe"
    ];

    /// <summary>
    /// Comandos com risco igual ou maior que este valor exigem confirmação do usuário.
    /// Padrão: <see cref="CommandRiskLevel.High"/>. Use <see cref="CommandRiskLevel.Medium"/>
    /// para também confirmar cliques e digitação.
    /// </summary>
    public CommandRiskLevel ConfirmationThreshold { get; init; } = CommandRiskLevel.High;

    /// <summary>
    /// Nomes simples de executáveis (sem caminho) que o Atlas pode abrir sem confirmação.
    /// A comparação ignora maiúsculas/minúsculas.
    /// </summary>
    public HashSet<string> TrustedApplications { get; init; } =
        new(DefaultTrustedApplications, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Diretórios dos quais scripts Python e AutoHotkey podem ser executados.
    /// Por padrão, usa %LOCALAPPDATA%\\AtlasOS\\Scripts.
    /// </summary>
    public IReadOnlyList<string> AllowedScriptDirectories { get; init; } =
    [
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AtlasOS",
            "Scripts")
    ];

    /// <summary>Executável do interpretador Python, resolvido pelo Windows/PATH.</summary>
    public string PythonExecutable { get; init; } = "python";

    /// <summary>Executável do AutoHotkey, resolvido pelo Windows/PATH.</summary>
    public string AutoHotkeyExecutable { get; init; } = "AutoHotkey.exe";

    /// <summary>
    /// Fornece a área válida da tela. Quando nula, as coordenadas não são limitadas.
    /// </summary>
    public Func<ScreenBounds>? ScreenBoundsProvider { get; init; }

    /// <summary>
    /// Opções para uso real no Windows: limita o mouse à área virtual da tela.
    /// </summary>
    public static AuthorizationOptions CreateDefault(
        CommandRiskLevel confirmationThreshold = CommandRiskLevel.High) =>
        new()
        {
            ConfirmationThreshold = confirmationThreshold,
            ScreenBoundsProvider = GetVirtualScreen
        };

    private static ScreenBounds GetVirtualScreen()
    {
        var area = SystemInformation.VirtualScreen;

        return new ScreenBounds(area.Left, area.Top, area.Right, area.Bottom);
    }
}
