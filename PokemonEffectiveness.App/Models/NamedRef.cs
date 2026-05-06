namespace PokemonEffectiveness.App.Models;

/// <summary>
/// PokéAPI returns lots of "named references" — small objects that look like
/// { "name": "water", "url": "..." }. We only care about the name.
/// </summary>
public class NamedRef
{
    public string Name { get; set; } = string.Empty;
}
