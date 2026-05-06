using PokemonEffectiveness.App.Models;

namespace PokemonEffectiveness.App.Services;

/// <summary>
/// Abstraction for the PokéAPI HTTP client.
/// We depend on the interface (not the concrete class) everywhere so tests
/// can swap in a mock that returns canned responses without making real HTTP calls.
/// Both methods return null when the API responds with 404.
/// </summary>
public interface IPokeApiClient
{
    Task<PokemonResponse?> GetPokemonAsync(string name, CancellationToken ct = default);
    Task<TypeResponse?> GetTypeAsync(string typeName, CancellationToken ct = default);
}
