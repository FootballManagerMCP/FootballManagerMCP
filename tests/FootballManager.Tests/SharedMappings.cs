using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Tests;

/// <summary>
/// The clients map through Mapster's global settings, as the API registers them. Once for all the test classes: they run
/// side by side, and registering again while another one compiles a mapping breaks it.
/// </summary>
internal static class SharedMappings
{
    private static readonly Lazy<bool> Registered = new(() =>
    {
        new MappingConfig().Register(TypeAdapterConfig.GlobalSettings);
        return true;
    });

    public static void Register() => _ = Registered.Value;
}
