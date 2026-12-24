// Copyright Amazon.com, Inc. or its affiliates. All Rights Reserved.

#pragma warning disable ASPIREAWSPUBLISHERS001

using System.Text.Json;
using Amazon.CDK;
using Amazon.CDK.AWS.EC2;
using Aspire.Hosting.AWS.Deployment;
using Xunit;
using Environment = Amazon.CDK.Environment;

namespace Aspire.Hosting.AWS.UnitTests.Deployment;

[Collection("CDKDeploymentTests")]
public class CDKContextAvailabilityZonesTests
{
    private const string Account = "123456789012";
    private const string Region = "eu-central-1";
    private const string ContextKey = $"availability-zones:account={Account}:region={Region}";

    [Fact]
    public void AddAvailabilityZonesContext_AddsZonesWhenContextHasNone()
    {
        var environment = CreateEnvironment(_ => ["eu-central-1a", "eu-central-1b", "eu-central-1c"]);

        var context = environment.AddAvailabilityZonesContext(null, CreateCDKEnvironment(), null);

        Assert.NotNull(context);
        Assert.Equal(new[] { "eu-central-1a", "eu-central-1b", "eu-central-1c" }, context[ContextKey]);
    }

    [Fact]
    public void AddAvailabilityZonesContext_KeepsOtherContextValues()
    {
        var environment = CreateEnvironment(_ => ["eu-central-1a", "eu-central-1b"]);
        var existing = new Dictionary<string, object> { ["some-key"] = "some-value" };

        var context = environment.AddAvailabilityZonesContext(existing, CreateCDKEnvironment(), null);

        Assert.NotNull(context);
        Assert.Equal("some-value", context["some-key"]);
        Assert.True(context.ContainsKey(ContextKey));
    }

    [Fact]
    public void AddAvailabilityZonesContext_DoesNotLookUpZonesTheContextAlreadyHas()
    {
        var lookups = 0;
        var environment = CreateEnvironment(_ =>
        {
            lookups++;
            return ["eu-central-1a"];
        });
        var existing = new Dictionary<string, object> { [ContextKey] = new object[] { "eu-central-1b", "eu-central-1c" } };

        var context = environment.AddAvailabilityZonesContext(existing, CreateCDKEnvironment(), null);

        Assert.Same(existing, context);
        Assert.Equal(0, lookups);
    }

    [Fact]
    public void AddAvailabilityZonesContext_SkipsEnvironmentAgnosticStacks()
    {
        var lookups = 0;
        var environment = CreateEnvironment(_ =>
        {
            lookups++;
            return ["eu-central-1a"];
        });

        var context = environment.AddAvailabilityZonesContext(null, new Environment { Region = Region }, null);

        Assert.Null(context);
        Assert.Equal(0, lookups);
    }

    [Fact]
    public void AddAvailabilityZonesContext_ReturnsContextUnchangedWhenLookupFails()
    {
        var environment = CreateEnvironment(_ => throw new InvalidOperationException("no credentials"));
        var existing = new Dictionary<string, object> { ["some-key"] = "some-value" };

        var context = environment.AddAvailabilityZonesContext(existing, CreateCDKEnvironment(), null);

        Assert.Same(existing, context);
    }

    [Fact]
    public void AddAvailabilityZonesContext_IgnoresEmptyLookupResult()
    {
        var environment = CreateEnvironment(_ => []);

        var context = environment.AddAvailabilityZonesContext(null, CreateCDKEnvironment(), null);

        Assert.Null(context);
    }

    [Fact]
    public void SynthesizedVpcUsesLookedUpZones()
    {
        var environment = CreateEnvironment(_ => ["eu-central-1a", "eu-central-1b", "eu-central-1c"]);
        var context = environment.AddAvailabilityZonesContext(null, CreateCDKEnvironment(), null);

        var outputPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var app = new App(new AppProps { Outdir = outputPath, Context = context });
        var stack = new Stack(app, "ZonesStack", new StackProps { Env = CreateCDKEnvironment() });
        new Vpc(stack, "Vpc", new VpcProps { MaxAzs = 2 });

        var assembly = app.Synth();

        Assert.Empty(assembly.Manifest.Missing ?? []);
        var zones = ReadSubnetAvailabilityZones(Path.Combine(outputPath, "ZonesStack.template.json"));
        Assert.Equal(new[] { "eu-central-1a", "eu-central-1b" }, zones.Distinct().OrderBy(zone => zone));
    }

    [Fact]
    public void ThrowIfContextIsMissing_ThrowsWhenZonesAreMissing()
    {
        var app = new App(new AppProps { Outdir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) });
        var stack = new Stack(app, "MissingStack", new StackProps { Env = CreateCDKEnvironment() });
        new Vpc(stack, "Vpc", new VpcProps { MaxAzs = 2 });

        var assembly = app.Synth();

        var exception = Assert.Throws<InvalidOperationException>(() => CDKPublishingStep.ThrowIfContextIsMissing(assembly.Manifest.Missing));
        Assert.Contains(ContextKey, exception.Message);
    }

    [Fact]
    public void ThrowIfContextIsMissing_AllowsEnvironmentAgnosticStacks()
    {
        var app = new App(new AppProps { Outdir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) });
        var stack = new Stack(app, "AgnosticStack");
        new Vpc(stack, "Vpc", new VpcProps { MaxAzs = 2 });

        var assembly = app.Synth();

        CDKPublishingStep.ThrowIfContextIsMissing(assembly.Manifest.Missing);
    }

    private static Environment CreateCDKEnvironment() => new() { Account = Account, Region = Region };

    private static AWSCDKEnvironmentResource<Stack> CreateEnvironment(Func<string, IList<string>> lookup)
    {
        var environment = new AWSCDKEnvironmentResource<Stack>(
            "test-env",
            isPublishMode: true,
            CDKDefaultsProviderFactory.Preview_V1,
            (app, props) => new Stack(app, "TestStack", props),
            null);

        environment.AvailabilityZoneLookup = lookup;
        return environment;
    }

    private static List<string> ReadSubnetAvailabilityZones(string templatePath)
    {
        using var template = JsonDocument.Parse(File.ReadAllText(templatePath));
        return template.RootElement.GetProperty("Resources").EnumerateObject()
            .Where(resource => resource.Value.GetProperty("Type").GetString() == "AWS::EC2::Subnet")
            .Select(resource => resource.Value.GetProperty("Properties").GetProperty("AvailabilityZone").GetString()!)
            .ToList();
    }
}
