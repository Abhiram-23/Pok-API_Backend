using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PokemonEffectiveness.App.Exceptions;
using PokemonEffectiveness.App.Services;

// -----------------------------------------------------------------------------
// 1. Build the host. Host.CreateApplicationBuilder gives us the same DI,
//    configuration, and logging infrastructure used by ASP.NET / worker services.
// -----------------------------------------------------------------------------
var builder = Host.CreateApplicationBuilder(args);

// Quiet down the default logging so the console output is clean for the user.
// HttpClientFactory logs every request at Information by default; we only
// want Warnings or worse to surface.
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// Register a typed HttpClient. HttpClientFactory will manage the lifetime of
// HttpClient and its underlying handlers — this is the recommended pattern
// in .NET because new'ing up HttpClient yourself can leak sockets.
builder.Services.AddHttpClient<IPokeApiClient, PokeApiClient>(c =>
{
    c.BaseAddress = new Uri("https://pokeapi.co/api/v2/");
    c.Timeout = TimeSpan.FromSeconds(30);
    c.DefaultRequestHeaders.Add("User-Agent", "PokemonEffectivenessCLI/1.0");
});

// The analyzer depends on IPokeApiClient (which we just registered), so DI
// will inject the right instance when we resolve IEffectivenessAnalyzer.
builder.Services.AddSingleton<IEffectivenessAnalyzer, EffectivenessAnalyzer>();

using var host = builder.Build();
var analyzer = host.Services.GetRequiredService<IEffectivenessAnalyzer>();

// -----------------------------------------------------------------------------
// 2. Read user input. We accept it on the command line OR via stdin so the
//    app is friendly both interactively and when scripted.
// -----------------------------------------------------------------------------
string? name;
if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
{
    name = args[0];
}
else
{
    Console.Write("Enter a Pokémon name: ");
    name = Console.ReadLine();
}

if (string.IsNullOrWhiteSpace(name))
{
    Console.WriteLine("No Pokémon name provided. Exiting.");
    return 1;
}

// -----------------------------------------------------------------------------
// 3. Run the analyzer with broad exception handling so the user always gets
//    a human-readable message instead of a stack trace.
// -----------------------------------------------------------------------------
try
{
    var result = await analyzer.AnalyzeAsync(name.Trim());

    Console.WriteLine();
    Console.WriteLine($"{Capitalize(result.PokemonName)} ({string.Join(", ", result.Types)})");
    Console.WriteLine(new string('-', 40));

    Console.WriteLine("Strong against:");
    PrintList(result.StrongAgainst);

    Console.WriteLine();
    Console.WriteLine("Weak against:");
    PrintList(result.WeakAgainst);

    return 0;
}
catch (PokemonNotFoundException ex)
{
    Console.WriteLine($"Couldn't find a Pokémon named '{ex.PokemonName}'. Check the spelling and try again.");
    return 2;
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Network error talking to PokéAPI: {ex.Message}");
    return 3;
}
catch (TaskCanceledException)
{
    Console.WriteLine("Request to PokéAPI timed out. Check your internet connection and try again.");
    return 4;
}
catch (Exception ex)
{
    // Catch-all so the user never sees an unhandled exception screen.
    Console.WriteLine($"Something went wrong: {ex.Message}");
    return 5;
}

static void PrintList(IReadOnlySet<string> items)
{
    if (items.Count == 0)
    {
        Console.WriteLine("  (none)");
        return;
    }

    foreach (var name in items.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
    {
        Console.WriteLine($"  - {name}");
    }
}

static string Capitalize(string s) =>
    string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
