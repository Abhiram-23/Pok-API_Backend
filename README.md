# Pokémon Effectiveness CLI

A C# console application that uses [PokéAPI](https://pokeapi.co) to determine
a given Pokémon's strengths and weaknesses against other Pokémon types.

## What it does

You give it a Pokémon name. It looks up the Pokémon's type (or types), pulls
the damage relations for each type from PokéAPI, and prints two lists: types
the input Pokémon is **strong against** and types it is **weak against**.

The classification rules come from the assignment:

A type is **strong** against another type if it:
- does double damage to it, OR
- takes no damage from it, OR
- takes half damage from it

A type is **weak** against another type if it:
- does no damage to it, OR
- does half damage to it, OR
- takes double damage from it

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download) or newer
- An internet connection (the app calls https://pokeapi.co)

## How to run

From the repository root:

```bash
# restore packages and build
dotnet build

# run interactively
dotnet run --project PokemonEffectiveness.App

# or pass the name as an argument
dotnet run --project PokemonEffectiveness.App -- pikachu
```

### Example

```
$ dotnet run --project PokemonEffectiveness.App -- pikachu

Pikachu (electric)
----------------------------------------
Strong against:
  - electric
  - flying
  - steel
  - water

Weak against:
  - dragon
  - grass
  - ground
```

## How to run the tests

```bash
dotnet test
```

The test project mocks the PokéAPI client so tests run instantly and offline.

## Project structure

```
PokemonEffectiveness/
├── PokemonEffectiveness.sln
├── PokemonEffectiveness.App/
│   ├── Program.cs                # Entry point — DI wiring + I/O + error handling
│   ├── Models/                   # Plain data classes mirroring PokéAPI JSON
│   │   ├── NamedRef.cs
│   │   ├── PokemonResponse.cs
│   │   ├── TypeResponse.cs
│   │   └── EffectivenessResult.cs
│   ├── Services/
│   │   ├── IPokeApiClient.cs     # HTTP-layer interface
│   │   ├── PokeApiClient.cs      # HTTP-layer implementation
│   │   ├── IEffectivenessAnalyzer.cs
│   │   └── EffectivenessAnalyzer.cs  # Pure logic — what's "strong" vs "weak"
│   └── Exceptions/
│       └── PokemonNotFoundException.cs
└── PokemonEffectiveness.Tests/
    └── EffectivenessAnalyzerTests.cs
```

## Design notes

- **Dependency injection** via `Microsoft.Extensions.Hosting`. The analyzer
  depends on `IPokeApiClient` (an interface), not on `HttpClient` directly.
  That makes the analyzer easy to unit test with a mocked client.
- **HttpClientFactory** (`AddHttpClient<TInterface, TImpl>`) is used instead
  of `new HttpClient()` to avoid socket exhaustion and to centralize the
  base URL.
- **Errors are caught at the top level** of `Program.cs` and translated to
  human-readable messages: not found, network error, timeout, generic.
- **A type can appear in both buckets** if a dual-type Pokémon's two types
  disagree (e.g. one type is strong against ground while the other is weak
  to it). The current implementation reports it in both lists; a more
  sophisticated implementation would compute the multiplicative damage
  multiplier and pick a winner per opposing type.

## Exit codes

| Code | Meaning                                  |
|------|------------------------------------------|
| 0    | Success                                  |
| 1    | No Pokémon name provided                 |
| 2    | Pokémon not found                        |
| 3    | Network error                            |
| 4    | Request timed out                        |
| 5    | Unhandled error                          |
