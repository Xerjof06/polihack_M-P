using System.Text.RegularExpressions;
using System.Xml.Linq;

using Bmw.Api.Tests.Infrastructure;
using Bmw.Application.Diagnostics;
using Bmw.Domain.Diagnostics;

namespace Bmw.Api.Tests.Layering;

public sealed partial class LayeringTests
{
    private static readonly Regex _abstractionsPackage = AbstractionPackageRegex();

    [Fact]
    public void DomainHasNoProjectOrPackageReferences()
    {
        XDocument project = LoadProject("Bmw.Domain");

        Assert.Empty(Elements(project, "ProjectReference"));
        Assert.Empty(Elements(project, "PackageReference"));
        Assert.Empty(Elements(project, "FrameworkReference"));

        string[] references = [.. typeof(CarDataVehicleProfile).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty)];
        Assert.DoesNotContain(references, name => name.StartsWith("Bmw.", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ApplicationReferencesOnlyDomainAndAbstractions()
    {
        XDocument project = LoadProject("Bmw.Application");

        XElement reference = Assert.Single(Elements(project, "ProjectReference"));
        string include = ((string?)reference.Attribute("Include") ?? string.Empty).Replace('\\', '/');
        Assert.EndsWith("Bmw.Domain.csproj", include, StringComparison.Ordinal);
        Assert.Empty(Elements(project, "FrameworkReference"));

        string[] packages =
        [
            .. Elements(project, "PackageReference")
                .Select(p => ((string?)p.Attribute("Include") ?? string.Empty).Trim()),
        ];

        Assert.All(packages, package => Assert.True(
            _abstractionsPackage.IsMatch(package),
            $"Bmw.Application may not reference non-abstraction package '{package}'"));

        string[] assemblyRefs = [.. typeof(IDiagnosticsService).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty)];
        Assert.DoesNotContain(assemblyRefs, name => name.Equals("Bmw.Infrastructure", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(assemblyRefs, name => name.Equals("OpenAI", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(assemblyRefs, name => name.StartsWith("Microsoft.AspNetCore.", StringComparison.OrdinalIgnoreCase));
    }

    private static XDocument LoadProject(string projectName) =>
        XDocument.Load(Path.Combine(ApiTestHost.ApiFolder, "src", projectName, $"{projectName}.csproj"));

    private static IEnumerable<XElement> Elements(XDocument document, string localName) =>
        document.Descendants().Where(element => element.Name.LocalName == localName);

    [GeneratedRegex(@"^Microsoft\.Extensions\.[A-Za-z.]+\.Abstractions$", RegexOptions.CultureInvariant)]
    private static partial Regex AbstractionPackageRegex();
}
