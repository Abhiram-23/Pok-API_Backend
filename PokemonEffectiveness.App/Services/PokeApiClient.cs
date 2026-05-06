using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PokemonEffectiveness.App.Models;

namespace PokemonEffectiveness.App.Services;

/// <summary>
/// Concrete HTTP implementation of IPokeApiClient.
/// HttpClient is injected via HttpClientFactory (see Program.cs) so that
/// connection pooling and DNS refresh are handled correctly by the framework.
/// BaseAddress is set during DI registration, so paths here are relative.
/// </summary>
public class PokeApiClient : IPokeApiClient
{
    private readonly HttpClient _http;

    // PokéAPI returns snake_case JSON (e.g., "double_damage_to").
    // SnakeCaseLower naming policy maps that to PascalCase C# properties.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
    };

    public PokeApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<PokemonResponse?> GetPokemonAsync(string name, CancellationToken ct = default)
    {
        // PokéAPI is case-sensitive and uses lowercase names.
        var safeName = Uri.EscapeDataString(name.Trim().ToLowerInvariant());
        return await GetAsync<PokemonResponse>($"pokemon/{safeName}", ct);
    }

    public async Task<TypeResponse?> GetTypeAsync(string typeName, CancellationToken ct = default)
    {
        var safeName = Uri.EscapeDataString(typeName.Trim().ToLowerInvariant());
        return await GetAsync<TypeResponse>($"type/{safeName}", ct);
    }

    private async Task<T?> GetAsync<T>(string relativeUrl, CancellationToken ct)
    {
        using var resp = await _http.GetAsync(relativeUrl, ct);

        // 404 is meaningful (not found) — we return null and let the analyzer decide.
        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return default;
        }

        // For any other non-success status, throw so DI/HttpClient logging can capture it.
        resp.EnsureSuccessStatusCode();

        return await resp.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }
}
