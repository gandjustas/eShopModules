namespace eShop.ServiceDefaults;

/// <summary>
/// Fills the database after the host has migrated it. A module registers its seeder, the host runs them
/// all once the one shared context is up to date.
/// </summary>
[MultipleImplementations]
public interface IModuleSeeder
{
    Task SeedAsync();
}

// FusionModules matches this attribute by name: the type is consumed as IEnumerable<T>, so several modules
// register it on purpose
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class)]
internal sealed class MultipleImplementationsAttribute : Attribute;
