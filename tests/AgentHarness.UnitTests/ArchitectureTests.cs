using System.Xml.Linq;

namespace AgentHarness.UnitTests;

public sealed class ArchitectureTests
{
    [Theory]
    [InlineData("Domain", "")]
    [InlineData("Application", "Domain")]
    [InlineData("Runtime", "Application")]
    [InlineData("Semantic", "Application")]
    public void InnerLayersOnlyReferenceTheirDeclaredBoundary(string project, string allowed)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AgentHarness.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var name = $"AgentHarness.{project}";
        var definition = XDocument.Load(Path.Combine(directory.FullName, "src", name, name + ".csproj"));
        var references = definition.Descendants("ProjectReference")
            .Select(element => Path.GetFileNameWithoutExtension((string?)element.Attribute("Include")));
        Assert.Equal(allowed.Length == 0 ? [] : new[] { "AgentHarness." + allowed }, references);
        Assert.Empty(definition.Descendants("PackageReference"));
        Assert.Empty(definition.Descendants("FrameworkReference"));
    }
}
