using System.Reflection;
using NetArchTest.Rules;
using ArchResult = NetArchTest.Rules.TestResult;
using Orders.Adapters.Payments.Fake;
using Orders.Adapters.Persistence.InMemory;
using Orders.Adapters.Persistence.Postgres;
using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Architecture.Tests;

/// <summary>The dependency rule of the hexagon, checked on every build instead of trusted to code review.</summary>
public sealed class DependencyRulesTests
{
    private static readonly Assembly Domain = typeof(Order).Assembly;
    private static readonly Assembly Application = typeof(IOrderRepository).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly Dictionary<string, Assembly> Adapters = new()
    {
        ["Orders.Adapters.Persistence.InMemory"] = typeof(InMemoryOrderRepository).Assembly,
        ["Orders.Adapters.Persistence.Postgres"] = typeof(PostgresOrderRepository).Assembly,
        ["Orders.Adapters.Payments.Fake"] = typeof(FakePaymentGateway).Assembly,
    };

    public static TheoryData<string> AdapterNames() => new(Adapters.Keys);

    [Fact]
    public void Domain_depends_on_nothing_but_the_base_class_library()
    {
        var result = Types.InAssembly(Domain)
            .ShouldNot()
            .HaveDependencyOnAny("Orders.Application", "Orders.Adapters", "Orders.Api", "Microsoft", "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
        Assert.All(ReferencedAssemblies(Domain), name => Assert.StartsWith("System", name));
    }

    [Fact]
    public void Application_depends_only_on_the_domain()
    {
        var result = Types.InAssembly(Application)
            .ShouldNot()
            .HaveDependencyOnAny("Orders.Adapters", "Orders.Api", "Microsoft", "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
        Assert.All(ReferencedAssemblies(Application), name =>
            Assert.True(name == "Orders.Domain" || name.StartsWith("System", StringComparison.Ordinal), $"Referência inesperada: {name}"));
    }

    [Theory]
    [MemberData(nameof(AdapterNames))]
    public void Adapters_do_not_know_each_other_nor_the_api(string adapter)
    {
        var forbidden = Adapters.Keys.Where(name => name != adapter).Append("Orders.Api").ToArray();

        var result = Types.InAssembly(Adapters[adapter])
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Only_the_api_references_every_adapter()
    {
        var apiReferences = ReferencedAssemblies(Api);
        Assert.All(Adapters.Keys, adapter => Assert.Contains(adapter, apiReferences));

        var others = Adapters.Values.Append(Application).Append(Domain);
        foreach (var assembly in others)
        {
            var references = ReferencedAssemblies(assembly);
            Assert.DoesNotContain(references, name => name.StartsWith("Orders.Adapters", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void The_rules_can_fail()
    {
        // The API really depends on ASP.NET Core and on the adapters, so the same rule must fail there.
        // Guards against a rule that passes because it checks nothing.
        var result = Types.InAssembly(Api)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft", "Orders.Adapters")
            .GetResult();

        Assert.False(result.IsSuccessful);
    }

    private static string[] ReferencedAssemblies(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    private static string Describe(ArchResult result) =>
        result.IsSuccessful ? string.Empty : "Tipos que violam a regra: " + string.Join(", ", result.FailingTypeNames ?? []);
}
