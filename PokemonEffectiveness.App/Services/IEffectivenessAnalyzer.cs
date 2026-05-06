using PokemonEffectiveness.App.Models;

namespace PokemonEffectiveness.App.Services;

/// <summary>
/// Top-level service that turns a Pokémon name into an EffectivenessResult.
/// This is the only thing Program.cs needs to know about — everything else
/// is wired up underneath via DI.
/// </summary>
public interface IEffectivenessAnalyzer
{
    Task<EffectivenessResult> AnalyzeAsync(string pokemonName, CancellationToken ct = default);
}
