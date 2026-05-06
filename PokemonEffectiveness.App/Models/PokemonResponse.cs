namespace PokemonEffectiveness.App.Models;

/// <summary>
/// Shape of the JSON returned by GET /pokemon/{name}.
/// We only model the fields we actually use — the real response is much larger.
/// </summary>
public class PokemonResponse
{
    public string Name { get; set; } = string.Empty;
    public List<PokemonType> Types { get; set; } = new();
}

public class PokemonType
{
    /// <summary>
    /// Slot is 1 or 2 — Pokémon can have up to two types.
    /// We keep it for completeness, even though we don't currently use it.
    /// </summary>
    public int Slot { get; set; }
    public NamedRef Type { get; set; } = new();
}
