global using Xunit;

namespace eShop.Topology.Tests;

/// <summary>
/// Every service starts as the host of its topology loads it and gives what it has to give: its routes, its tables and the
/// services that make it work (<see cref="ModuleExpectations"/>). The host adds its own, so what a service gives is checked
/// by what must be there, not by the whole list. When a service moves to another host only <see cref="Topologies"/> changes.
/// </summary>
public class TopologyTests
{
    public static TheoryData<string> Names => new(Topologies.Current.Select(t => t.Name));

    [Fact]
    public void EveryService_HasATopology_AndExpectations()
    {
        string[] topologies = [.. Topologies.Current.Select(t => t.Name).Order(StringComparer.Ordinal)];
        string[] expectations = [.. ModuleExpectations.Modules.Keys.Order(StringComparer.Ordinal)];

        Assert.Equal(expectations, topologies);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Serves_the_key_routes_of_the_service(string name)
    {
        var topology = Find(name);
        await using var host = TopologyHost.Start(topology);

        CheckLost(
            ModuleExpectations.Modules[name].Routes.Select(route => Prefixed(route, topology.RoutePrefix)),
            TopologyProbe.Routes(host));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Owns_the_tables_of_the_service(string name)
    {
        var topology = Find(name);
        await using var host = TopologyHost.Start(topology);

        CheckLost(ModuleExpectations.Modules[name].Tables, TopologyProbe.Tables(host));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Registers_the_services_that_make_the_service_work(string name)
    {
        var topology = Find(name);
        await using var host = TopologyHost.Start(topology);

        CheckLost(ModuleExpectations.Modules[name].Services, TopologyProbe.Registered(host));
    }

    static void CheckLost(IEnumerable<string> expected, string[] actual)
    {
        var lost = expected.Where(line => !actual.Contains(line)).ToArray();
        Assert.True(lost.Length == 0, "The service does not give any more:" + Environment.NewLine + string.Join(Environment.NewLine, lost));
    }

    static Topology Find(string name) => Topologies.Current.Single(t => t.Name == name);

    // "GET /items" -> "GET /basket/items"; the method and the star stay where they are
    static string Prefixed(string route, string prefix)
    {
        if (prefix.Length == 0)
            return route;

        var space = route.IndexOf(' ');
        return $"{route[..space]} {prefix.TrimEnd('/')}{route[(space + 1)..]}";
    }
}
