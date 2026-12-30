using System.IO;

namespace Atlas.Core.Authorization;

/// <summary>
/// Valida se um script existe, possui extensão suportada e está dentro de uma pasta autorizada.
/// </summary>
public static class ScriptPathPolicy
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".py", ".ahk" };

    public static bool TryValidate(
        string path,
        IEnumerable<string> allowedDirectories,
        out string fullPath,
        out string reason)
    {
        fullPath = string.Empty;
        reason = string.Empty;

        if (string.IsNullOrWhiteSpace(path))
        {
            reason = "O caminho do script é obrigatório.";
            return false;
        }

        string candidate;
        try
        {
            candidate = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            reason = "O caminho do script é inválido.";
            return false;
        }

        if (!SupportedExtensions.Contains(Path.GetExtension(candidate)))
        {
            reason = "Apenas scripts .py e .ahk são suportados.";
            return false;
        }

        var isAllowed = false;

        foreach (var directory in allowedDirectories ?? [])
        {
            if (string.IsNullOrWhiteSpace(directory))
                continue;

            string root;
            try
            {
                root = Path.GetFullPath(directory);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                continue;
            }

            var relative = Path.GetRelativePath(root, candidate);
            if (relative == "." ||
                relative.Equals("..", StringComparison.Ordinal) ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                Path.IsPathRooted(relative))
                continue;

            // Evita que uma junction/link dentro da pasta autorizada aponte para fora.
            try
            {
                if (!Directory.Exists(root) ||
                    (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                    continue;

                var segments = relative.Split(
                    [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                    StringSplitOptions.RemoveEmptyEntries);

                var current = root;
                var containsReparsePoint = false;

                foreach (var segment in segments.Take(segments.Length - 1))
                {
                    current = Path.Combine(current, segment);
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    {
                        containsReparsePoint = true;
                        break;
                    }
                }

                if (containsReparsePoint)
                    continue;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            isAllowed = true;
            break;
        }

        if (!isAllowed)
        {
            reason = "O script está fora dos diretórios autorizados.";
            return false;
        }

        if (!File.Exists(candidate))
        {
            reason = "O arquivo de script não foi encontrado.";
            return false;
        }

        try
        {
            if ((File.GetAttributes(candidate) & FileAttributes.ReparsePoint) != 0)
            {
                reason = "Scripts que são links simbólicos ou pontos de nova análise não são permitidos.";
                return false;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            reason = "Não foi possível validar o arquivo de script.";
            return false;
        }

        fullPath = candidate;
        return true;
    }
}
