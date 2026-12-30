namespace Atlas.Core.Models;

public class CommandContext
{
    public Dictionary<string, CommandResult> Results { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetResult(string commandName, out CommandResult? result)
    {
        return Results.TryGetValue(commandName, out result);
    }
}
