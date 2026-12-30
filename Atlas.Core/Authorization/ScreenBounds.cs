namespace Atlas.Core.Authorization;

/// <summary>
/// Área da tela em que o ponteiro pode ser posicionado.
/// <paramref name="Right"/> e <paramref name="Bottom"/> são exclusivos.
/// </summary>
public readonly record struct ScreenBounds(int Left, int Top, int Right, int Bottom)
{
    public bool Contains(int x, int y) =>
        x >= Left && x < Right && y >= Top && y < Bottom;
}
