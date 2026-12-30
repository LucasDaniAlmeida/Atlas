using System;

namespace Atlas.Core.Models;

public class CommandResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public object? Data { get; init; }
    public Exception? Exception { get; init; }
}
