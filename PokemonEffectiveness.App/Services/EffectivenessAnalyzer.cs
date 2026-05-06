using PokemonEffectiveness.App.Exceptions;
using PokemonEffectiveness.App.Models;

namespace PokemonEffectiveness.App.Services;

/// <summary>
/// The actual logic. No HTTP, no console — just pure computation on data
/// fetched via the injected IPokeApiClient. That separation is what makes
/// this class easy to unit test (see PokemonEffectiveness.Tests).
///
/// Rules from the assignment:
///   STRONG against another type if the input type:
///     - does double damage to it
///     - takes no damage from it
///     - takes half damage from it
///   WEAK against another type if the input type:
///     - does no damage to it
///     - does half damage to it
///     - takes double damage from it
/// </summary>
public class EffectivenessAnalyzer : IEffectivenessAnalyzer
{
    private readonly IPokeApiClient _api;

    public EffectivenessAnalyzer(IPokeApiClient api)
    {
        _api = api;
    }

    public async Task<EffectivenessResult> AnalyzeAsync(string pokemonName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(pokemonName))
        {
            throw new ArgumentException("Pokemon name must not be empty.", nameof(pokemonName));
        }

        // 1. Fetch the Pokémon to discover its type(s).
        var pokemon = await _api.GetPokemonAsync(pokemonName, ct);
        if (pokemon is null)
        {
            throw new PokemonNotFoundException(pokemonName);
        }

        var typeNames = pokemon.Types
            .Select(t => t.Type.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList();

        var strong = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var weak = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 2. For every type the Pokémon has, fetch its damage relations
        //    and bucket the other types into strong/weak according to the rules.
        foreach (var typeName in typeNames)
        {
            var typeData = await _api.GetTypeAsync(typeName, ct);
            if (typeData is null)
            {
                // Type couldn't be loaded — skip rather than crash. Unusual but possible.
                continue;
            }

            var dr = typeData.DamageRelations;

            // STRONG bucket
            AddAll(strong, dr.DoubleDamageTo);   // does double damage TO them
            AddAll(strong, dr.NoDamageFrom);     // takes no damage FROM them
            AddAll(strong, dr.HalfDamageFrom);   // takes half damage FROM them

            // WEAK bucket
            AddAll(weak, dr.NoDamageTo);         // does no damage TO them
            AddAll(weak, dr.HalfDamageTo);       // does half damage TO them
            AddAll(weak, dr.DoubleDamageFrom);   // takes double damage FROM them
        }

        return new EffectivenessResult
        {
            PokemonName = pokemon.Name,
            Types = typeNames,
            StrongAgainst = strong,
            WeakAgainst = weak,
        };
    }

    private static void AddAll(HashSet<string> set, IEnumerable<NamedRef> refs)
    {
        foreach (var r in refs)
        {
            if (!string.IsNullOrWhiteSpace(r.Name))
            {
                set.Add(r.Name);
            }
        }
    }
}
