using System.Text;

namespace Atlas.Core.Commands.Keyboard;

/// <summary>
/// Escapa os caracteres que o SendKeys interpreta como comandos, para que um texto
/// seja digitado literalmente. Sem isso, "%{F4}" enviaria ALT+F4 em vez de escrever o texto.
/// </summary>
public static class SendKeysEscaper
{
    private const string SpecialCharacters = "+^%~(){}[]";

    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var builder = new StringBuilder(text.Length);

        foreach (var c in text)
        {
            if (SpecialCharacters.Contains(c))
            {
                builder.Append('{').Append(c).Append('}');
            }
            else
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
