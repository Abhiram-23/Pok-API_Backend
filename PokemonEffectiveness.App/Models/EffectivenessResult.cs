namespace PokemonEffectiveness.App.Models;

/// <summary>
/// What the analyzer returns to the UI layer. A simple value object holding
/// the input Pokémon's name, its types, and the two type lists we computed.
/// </summary>
public class EffectivenessResult
{
    public string PokemonName { get; init; } = string.Empty;
    public IReadOnlyList<string> Types { get; init; } = Array.Empty<string>();
    public IReadOnlySet<string> StrongAgainst { get; init; } = new HashSet<string>();
    public IReadOnlySet<string> WeakAgainst { get; init; } = new HashSet<string>();
}
