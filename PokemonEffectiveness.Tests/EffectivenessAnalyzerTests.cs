using Moq;
using PokemonEffectiveness.App.Exceptions;
using PokemonEffectiveness.App.Models;
using PokemonEffectiveness.App.Services;
using Xunit;

namespace PokemonEffectiveness.Tests;

public class EffectivenessAnalyzerTests
{
    /// <summary>
    /// Helper that builds a Pokémon stub with the given types.
    /// </summary>
    private static PokemonResponse Pokemon(string name, params string[] types) => new()
    {
        Name = name,
        Types = types
            .Select((t, i) => new PokemonType { Slot = i + 1, Type = new NamedRef { Name = t } })
            .ToList(),
    };

    /// <summary>
    /// Helper that builds a TypeResponse with the given damage relations.
    /// Pass null for any list you don't care about.
    /// </summary>
    private static TypeResponse Type(
        string[]? doubleDamageTo = null,
        string[]? halfDamageTo = null,
        string[]? noDamageTo = null,
        string[]? doubleDamageFrom = null,
        string[]? halfDamageFrom = null,
        string[]? noDamageFrom = null) => new()
    {
        DamageRelations = new DamageRelations
        {
            DoubleDamageTo = (doubleDamageTo ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
            HalfDamageTo = (halfDamageTo ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
            NoDamageTo = (noDamageTo ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
            DoubleDamageFrom = (doubleDamageFrom ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
            HalfDamageFrom = (halfDamageFrom ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
            NoDamageFrom = (noDamageFrom ?? Array.Empty<string>()).Select(n => new NamedRef { Name = n }).ToList(),
        }
    };

    [Fact]
    public async Task SingleType_ClassifiesStrongAndWeakCorrectly()
    {
        // Pikachu is electric. Use a tiny synthetic damage chart so the
        // assertions stay focused on the rule mapping.
        var api = new Mock<IPokeApiClient>();
        api.Setup(x => x.GetPokemonAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Pokemon("pikachu", "electric"));

        api.Setup(x => x.GetTypeAsync("electric", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Type(
                doubleDamageTo: new[] { "water", "flying" },
                halfDamageTo:   new[] { "grass", "dragon" },
                noDamageTo:     new[] { "ground" },
                doubleDamageFrom: new[] { "ground" },
                halfDamageFrom: new[] { "electric", "steel" },
                noDamageFrom:   Array.Empty<string>()
            ));

        var analyzer = new EffectivenessAnalyzer(api.Object);
        var result = await analyzer.AnalyzeAsync("pikachu");

        // Strong: double_damage_to + half_damage_from + no_damage_from
        Assert.Contains("water", result.StrongAgainst);
        Assert.Contains("flying", result.StrongAgainst);
        Assert.Contains("electric", result.StrongAgainst);
        Assert.Contains("steel", result.StrongAgainst);

        // Weak: half_damage_to + no_damage_to + double_damage_from
        Assert.Contains("grass", result.WeakAgainst);
        Assert.Contains("dragon", result.WeakAgainst);
        Assert.Contains("ground", result.WeakAgainst);

        Assert.Equal("pikachu", result.PokemonName);
        Assert.Equal(new[] { "electric" }, result.Types);
    }

    [Fact]
    public async Task DualType_MergesBothTypesDamageRelations()
    {
        // Charizard is fire + flying. Both types' relations should contribute.
        var api = new Mock<IPokeApiClient>();
        api.Setup(x => x.GetPokemonAsync("charizard", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Pokemon("charizard", "fire", "flying"));

        api.Setup(x => x.GetTypeAsync("fire", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Type(doubleDamageTo: new[] { "grass" }));

        api.Setup(x => x.GetTypeAsync("flying", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Type(doubleDamageTo: new[] { "fighting" }));

        var analyzer = new EffectivenessAnalyzer(api.Object);
        var result = await analyzer.AnalyzeAsync("charizard");

        Assert.Contains("grass", result.StrongAgainst);
        Assert.Contains("fighting", result.StrongAgainst);
        Assert.Equal(new[] { "fire", "flying" }, result.Types);
    }

    [Fact]
    public async Task UnknownPokemon_ThrowsPokemonNotFoundException()
    {
        var api = new Mock<IPokeApiClient>();
        api.Setup(x => x.GetPokemonAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PokemonResponse?)null);

        var analyzer = new EffectivenessAnalyzer(api.Object);

        var ex = await Assert.ThrowsAsync<PokemonNotFoundException>(
            () => analyzer.AnalyzeAsync("notarealpokemon"));
        Assert.Equal("notarealpokemon", ex.PokemonName);
    }

    [Fact]
    public async Task EmptyName_ThrowsArgumentException()
    {
        var api = new Mock<IPokeApiClient>();
        var analyzer = new EffectivenessAnalyzer(api.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => analyzer.AnalyzeAsync(""));
        await Assert.ThrowsAsync<ArgumentException>(() => analyzer.AnalyzeAsync("   "));
    }

    [Fact]
    public async Task TypeReturnsNull_TypeIsSkippedWithoutCrash()
    {
        // If /type/{name} happens to 404 (unusual but possible), the analyzer
        // should skip that type rather than throw.
        var api = new Mock<IPokeApiClient>();
        api.Setup(x => x.GetPokemonAsync("ghostmon", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Pokemon("ghostmon", "phantasm"));
        api.Setup(x => x.GetTypeAsync("phantasm", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TypeResponse?)null);

        var analyzer = new EffectivenessAnalyzer(api.Object);
        var result = await analyzer.AnalyzeAsync("ghostmon");

        Assert.Empty(result.StrongAgainst);
        Assert.Empty(result.WeakAgainst);
    }
}
