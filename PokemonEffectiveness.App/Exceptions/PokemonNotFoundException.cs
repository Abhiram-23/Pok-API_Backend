namespace PokemonEffectiveness.App.Exceptions;

/// <summary>
/// Thrown when the user asks about a Pokémon name PokéAPI doesn't recognize
/// (the API returns 404 for those). We catch this in Program.cs to show a
/// friendly message instead of letting it crash the app.
/// </summary>
public class PokemonNotFoundException : Exception
{
    public string PokemonName { get; }

    public PokemonNotFoundException(string pokemonName)
        : base($"Pokémon '{pokemonName}' was not found.")
    {
        PokemonName = pokemonName;
    }
}
