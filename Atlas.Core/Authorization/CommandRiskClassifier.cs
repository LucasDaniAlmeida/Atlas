using System.Globalization;
using System.Text;
using Atlas.Core.Models;

namespace Atlas.Core.Authorization;

/// <summary>
/// Classifica o risco de um <see cref="CommandRequest"/> e valida seus parâmetros
/// antes da execução. Não executa nada e não pergunta ao usuário.
///
/// Regras importantes:
/// - parâmetros ausentes ou malformados são recusados (nunca chegam ao comando);
/// - teclas e atalhos só são aceitos se estiverem no vocabulário conhecido, o que
///   impede enviar sequências cruas do SendKeys (por exemplo "%{F4}") por press_key/hotkey;
/// - comandos sem regra aqui são tratados como risco alto (falha fechada), então um
///   comando novo exige confirmação até ser classificado.
/// </summary>
public sealed class CommandRiskClassifier
{
    private const int MaxDisplayLength = 80;

    private static readonly char[] PathCharacters = ['\\', '/', ':'];

    private static readonly HashSet<string> NavigationKeys =
        ["UP", "DOWN", "LEFT", "RIGHT", "HOME", "END", "PAGEUP", "PAGEDOWN"];

    private static readonly HashSet<string> OtherNamedKeys =
        ["ENTER", "TAB", "ESC", "BACKSPACE", "DELETE", "SPACE"];

    // Somente aliases que os comandos press_key/hotkey realmente convertem.
    private static readonly Dictionary<string, string> KeyAliases = new()
    {
        ["ESCAPE"] = "ESC",
        ["DEL"] = "DELETE"
    };

    private static readonly HashSet<string> LowRiskHotkeys =
        ["CTRL+A", "CTRL+C", "CTRL+F"];

    private static readonly HashSet<string> HighRiskHotkeys =
    [
        "ALT+F4",
        "CTRL+W",
        "CTRL+F4",
        "CTRL+Q",
        "CTRL+SHIFT+W",
        "CTRL+SHIFT+Q",
        "SHIFT+DELETE",
        "CTRL+SHIFT+DELETE",
        "CTRL+SHIFT+ESC",
        "CTRL+ALT+DELETE"
    ];

    private readonly AuthorizationOptions _options;

    public CommandRiskClassifier(AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options;
    }

    public CommandRiskAssessment Assess(CommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = request.commandName;

        if (string.IsNullOrWhiteSpace(name))
            return Denied("O nome do comando não foi informado.");

        // Mesma comparação do CommandRegistry (OrdinalIgnoreCase).
        if (Is(name, "wait"))
            return AssessWait(request);

        if (Is(name, "move_mouse"))
            return AssessMouse(request, "Mover o mouse para", CommandRiskLevel.Low);

        if (Is(name, "click"))
            return AssessMouse(request, "Clicar em", CommandRiskLevel.Medium);

        if (Is(name, "write_text"))
            return AssessWriteText(request);

        if (Is(name, "press_key"))
            return AssessPressKey(request);

        if (Is(name, "hotkey"))
            return AssessHotkey(request);

        if (Is(name, "open_application"))
            return AssessOpenApplication(request);

        if (Is(name, "list_files"))
            return AssessDirectory(request, "Listar conteúdo da pasta");

        if (Is(name, "search_files"))
            return AssessSearchFiles(request);

        if (Is(name, "open_file"))
            return AssessFilePath(request, "path", "Abrir arquivo", CommandRiskLevel.Low);

        if (Is(name, "create_folder"))
            return AssessFilePath(request, "path", "Criar pasta", CommandRiskLevel.Medium);

        if (Is(name, "run_script"))
            return AssessRunScript(request);

        return new CommandRiskAssessment(
            CommandRiskLevel.High,
            $"Comando sem política de risco definida: \"{Sanitize(name)}\"");
    }

    private static CommandRiskAssessment AssessWait(CommandRequest request)
    {
        if (!request.Parameters.TryGet<int>("milliseconds", out var milliseconds))
            return Denied("O parâmetro 'milliseconds' é obrigatório e deve ser um número inteiro.");

        return new CommandRiskAssessment(
            CommandRiskLevel.Low,
            $"Aguardar {milliseconds} ms");
    }

    private CommandRiskAssessment AssessMouse(
        CommandRequest request,
        string action,
        CommandRiskLevel risk)
    {
        if (!request.Parameters.TryGet<int>("x", out var x) ||
            !request.Parameters.TryGet<int>("y", out var y))
        {
            return Denied("Os parâmetros 'x' e 'y' são obrigatórios e devem ser números inteiros.");
        }

        var bounds = _options.ScreenBoundsProvider?.Invoke();

        if (bounds is { } area && !area.Contains(x, y))
            return Denied($"As coordenadas X={x}, Y={y} estão fora da tela.");

        return new CommandRiskAssessment(risk, $"{action} X={x}, Y={y}");
    }

    private static CommandRiskAssessment AssessWriteText(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("text", out var text) ||
            string.IsNullOrEmpty(text))
        {
            return Denied("O parâmetro 'text' é obrigatório.");
        }

        return new CommandRiskAssessment(
            CommandRiskLevel.Medium,
            $"Digitar na janela ativa: \"{Sanitize(text)}\"");
    }

    private static CommandRiskAssessment AssessPressKey(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("key", out var rawKey) ||
            string.IsNullOrWhiteSpace(rawKey))
        {
            return Denied("O parâmetro 'key' é obrigatório.");
        }

        if (!TryNormalizeKey(rawKey, out var key))
        {
            return Denied(
                $"Tecla não suportada: \"{Sanitize(rawKey)}\". Use write_text para digitar caracteres.");
        }

        var risk = NavigationKeys.Contains(key)
            ? CommandRiskLevel.Low
            : CommandRiskLevel.Medium;

        return new CommandRiskAssessment(risk, $"Pressionar a tecla {key}");
    }

    private static CommandRiskAssessment AssessHotkey(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("keys", out var keys) ||
            string.IsNullOrWhiteSpace(keys))
        {
            return Denied("O parâmetro 'keys' é obrigatório (ex.: CTRL+S).");
        }

        bool ctrl = false, alt = false, shift = false;
        var mainKeys = new List<string>();

        // Mesma separação usada pelo comando hotkey.
        foreach (var part in keys.Split(
            '+',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    ctrl = true;
                    break;

                case "ALT":
                    alt = true;
                    break;

                case "SHIFT":
                    shift = true;
                    break;

                default:
                    mainKeys.Add(part);
                    break;
            }
        }

        if (mainKeys.Count != 1)
            return Denied("Informe exatamente uma tecla principal no atalho (ex.: CTRL+S).");

        if (!TryNormalizeKey(mainKeys[0], out var mainKey))
            return Denied($"Tecla não suportada no atalho: \"{Sanitize(mainKeys[0])}\".");

        var canonicalParts = new List<string>();

        if (ctrl) canonicalParts.Add("CTRL");
        if (alt) canonicalParts.Add("ALT");
        if (shift) canonicalParts.Add("SHIFT");

        canonicalParts.Add(mainKey);

        var canonical = string.Join('+', canonicalParts);

        var risk =
            HighRiskHotkeys.Contains(canonical) ? CommandRiskLevel.High :
            LowRiskHotkeys.Contains(canonical) ? CommandRiskLevel.Low :
            CommandRiskLevel.Medium;

        return new CommandRiskAssessment(risk, $"Executar o atalho {canonical}");
    }

    private CommandRiskAssessment AssessOpenApplication(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("application", out var application) ||
            string.IsNullOrWhiteSpace(application))
        {
            return Denied("O parâmetro 'application' é obrigatório.");
        }

        // Só nomes simples podem ser confiáveis: qualquer caminho, unidade ou URL
        // (C:\x\notepad.exe, https://...) exige confirmação.
        var isBareName = application.IndexOfAny(PathCharacters) < 0;

        if (isBareName && _options.TrustedApplications.Contains(application))
        {
            return new CommandRiskAssessment(
                CommandRiskLevel.Low,
                $"Abrir o aplicativo confiável \"{Sanitize(application)}\"");
        }

        return new CommandRiskAssessment(
            CommandRiskLevel.High,
            $"Abrir \"{Sanitize(application)}\" (fora da lista de aplicativos confiáveis)");
    }

    private static CommandRiskAssessment AssessDirectory(CommandRequest request, string action)
    {
        if (!request.Parameters.TryGet<string>("directory", out var directory) ||
            string.IsNullOrWhiteSpace(directory))
        {
            return Denied("O parâmetro 'directory' é obrigatório.");
        }

        return new CommandRiskAssessment(
            CommandRiskLevel.Low,
            $"{action} \"{Sanitize(directory)}\"");
    }

    private static CommandRiskAssessment AssessSearchFiles(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("directory", out var directory) ||
            string.IsNullOrWhiteSpace(directory))
        {
            return Denied("O parâmetro 'directory' é obrigatório.");
        }

        if (!request.Parameters.TryGet<string>("search_term", out var searchTerm) ||
            string.IsNullOrWhiteSpace(searchTerm))
        {
            return Denied("O parâmetro 'search_term' é obrigatório.");
        }

        if (request.Parameters.Contains("recursive") &&
            !request.Parameters.TryGet<bool>("recursive", out _))
        {
            return Denied("O parâmetro 'recursive' deve ser booleano.");
        }

        var recursive = request.Parameters.TryGet<bool>("recursive", out var value) && value;

        return new CommandRiskAssessment(
            CommandRiskLevel.Low,
            $"Pesquisar por \"{Sanitize(searchTerm)}\" em \"{Sanitize(directory)}\"" +
            (recursive ? " (incluindo subpastas)" : string.Empty));
    }

    private CommandRiskAssessment AssessRunScript(CommandRequest request)
    {
        if (!request.Parameters.TryGet<string>("path", out var path) ||
            string.IsNullOrWhiteSpace(path))
            return Denied("O parâmetro 'path' é obrigatório.");

        if (!ScriptPathPolicy.TryValidate(
                path,
                _options.AllowedScriptDirectories,
                out var fullPath,
                out var reason))
            return Denied(reason);

        if (request.Parameters.Contains("arguments") &&
            !request.Parameters.TryGet<string[]>("arguments", out _))
            return Denied("O parâmetro 'arguments' deve ser uma lista de textos.");

        if (request.Parameters.Contains("timeout_seconds") &&
            (!request.Parameters.TryGet<int>("timeout_seconds", out var timeout) ||
             timeout is < 1 or > 300))
            return Denied("O parâmetro 'timeout_seconds' deve estar entre 1 e 300.");

        return new CommandRiskAssessment(
            CommandRiskLevel.Medium,
            $"Executar script {Path.GetFileName(fullPath)}");
    }

    private static CommandRiskAssessment AssessFilePath(
        CommandRequest request,
        string parameter,
        string action,
        CommandRiskLevel risk)
    {
        if (!request.Parameters.TryGet<string>(parameter, out var path) ||
            string.IsNullOrWhiteSpace(path))
        {
            return Denied($"O parâmetro '{parameter}' é obrigatório.");
        }

        return new CommandRiskAssessment(
            risk,
            $"{action}: \"{Sanitize(path)}\"");
    }

    private static bool TryNormalizeKey(string raw, out string key)
    {
        key = raw.Trim().ToUpperInvariant();

        if (KeyAliases.TryGetValue(key, out var canonical))
            key = canonical;

        return NavigationKeys.Contains(key)
            || OtherNamedKeys.Contains(key)
            || IsFunctionKey(key)
            || (key.Length == 1 && char.IsAsciiLetterOrDigit(key[0]));
    }

    private static bool IsFunctionKey(string key) =>
        key.Length is 2 or 3
        && key[0] == 'F'
        && int.TryParse(key.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && number is >= 1 and <= 24;

    /// <summary>
    /// Torna um texto vindo da IA seguro para exibir em uma linha: remove quebras de linha,
    /// caracteres de controle (inclui ESC) e de formatação (inclui inversão de texto),
    /// e limita o tamanho. Evita que o texto forje o prompt de confirmação.
    /// </summary>
    private static string Sanitize(string value)
    {
        var truncated = value.Length > MaxDisplayLength;
        var visible = truncated ? value[..MaxDisplayLength] : value;

        var builder = new StringBuilder(visible.Length);

        foreach (var c in visible)
        {
            switch (c)
            {
                case '\n':
                    builder.Append("\\n");
                    break;

                case '\r':
                    builder.Append("\\r");
                    break;

                case '\t':
                    builder.Append("\\t");
                    break;

                default:
                    if (char.IsControl(c) ||
                        CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format)
                    {
                        builder.Append('?');
                    }
                    else
                    {
                        builder.Append(c);
                    }
                    break;
            }
        }

        if (truncated)
        {
            builder
                .Append("... (+")
                .Append(value.Length - MaxDisplayLength)
                .Append(" caracteres)");
        }

        return builder.ToString();
    }

    private static bool Is(string name, string expected) =>
        string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);

    private static CommandRiskAssessment Denied(string reason) =>
        new(CommandRiskLevel.High, string.Empty, reason);
}
