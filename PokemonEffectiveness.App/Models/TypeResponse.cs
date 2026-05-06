namespace PokemonEffectiveness.App.Models;

/// <summary>
/// Shape of the JSON returned by GET /type/{name}.
/// The PokéAPI calls this object "TypeRelations" in its docs.
/// </summary>
public class TypeResponse
{
    public DamageRelations DamageRelations { get; set; } = new();
}

public class DamageRelations
{
    public List<NamedRef> DoubleDamageTo { get; set; } = new();
    public List<NamedRef> HalfDamageTo { get; set; } = new();
    public List<NamedRef> NoDamageTo { get; set; } = new();
    public List<NamedRef> DoubleDamageFrom { get; set; } = new();
    public List<NamedRef> HalfDamageFrom { get; set; } = new();
    public List<NamedRef> NoDamageFrom { get; set; } = new();
}
