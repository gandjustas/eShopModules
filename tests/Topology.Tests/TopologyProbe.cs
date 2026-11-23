using FusionModules.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace eShop.Topology.Tests;

/// <summary>Reads from a started host what <see cref="ModuleExpectations"/> asks for, in the same form.</summary>
public static class TopologyProbe
{
    public static string[] Routes(ITopologyHost host) =>
    [
        .. host.Services.Routes()
            .Select(route => $"{(route.Method == ModuleRoute.AnyMethod ? "*" : route.Method)} {route.Pattern}")
            .Distinct()
            .Order(StringComparer.Ordinal)
    ];

    /// <summary>The services as "Service -> Implementation" by the short names of the types.</summary>
    public static string[] Registered(ITopologyHost host) =>
    [
        .. host.Descriptors
            .Select(d => $"{ShortName(d.ServiceType)} -> {(Implementation(d) is { } impl ? ShortName(impl) : "factory")}")
            .Distinct()
            .Order(StringComparer.Ordinal)
    ];

    public static string[] Tables(ITopologyHost host)
    {
        using var scope = host.Services.CreateScope();
        var contexts = host.Descriptors
            .Select(d => d.ServiceType)
            .Where(type => typeof(DbContext).IsAssignableFrom(type) && type != typeof(DbContext))
            .Distinct();

        return
        [
            .. contexts
                .SelectMany(type => ((DbContext)scope.ServiceProvider.GetRequiredService(type)).Model.GetEntityTypes())
                .Where(entity => entity.GetTableName() is not null)
                .Select(entity => entity.GetSchema() is { } schema
                    ? $"{schema}.{entity.GetTableName()}"
                    : entity.GetTableName()!)
                .Distinct()
                .Order(StringComparer.Ordinal)
        ];
    }

    static Type? Implementation(ServiceDescriptor d) =>
        d.IsKeyedService ? d.KeyedImplementationType : d.ImplementationType;

    static string ShortName(Type type) => type.Name;
}
