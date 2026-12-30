using System.Globalization;

namespace Atlas.Core.Models;

public class CommandParameters
{
    private readonly Dictionary<string, object> _values = [];

    public void Set(string key, object value)
    {
        _values[key] = value;
    }

    /// <summary>
    /// Lê um parâmetro convertendo tipos compatíveis (por exemplo long ou "500" para int).
    /// Retorna o valor padrão quando o parâmetro não existe, é nulo ou não converte.
    /// </summary>
    public T? Get<T>(string key)
    {
        return TryGet<T>(key, out var value) ? value : default;
    }

    /// <summary>
    /// Tenta ler um parâmetro como <typeparamref name="T"/>, convertendo tipos compatíveis.
    /// Retorna false se o parâmetro não existe, é nulo ou não pode ser convertido.
    /// </summary>
    public bool TryGet<T>(string key, out T? value)
    {
        value = default;

        if (!_values.TryGetValue(key, out var raw) || raw is null)
            return false;

        if (raw is T exact)
        {
            value = exact;
            return true;
        }

        var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        if (raw is not IConvertible || !typeof(IConvertible).IsAssignableFrom(target))
            return false;

        try
        {
            value = (T)Convert.ChangeType(raw, target, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            return false;
        }
    }

    public bool Contains(string key)
    {
        return _values.ContainsKey(key);
    }
}
