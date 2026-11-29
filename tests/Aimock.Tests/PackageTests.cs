using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;
using Xunit;

namespace Aimock.Tests;

/// <summary>Packs the library the way the publish workflow does and checks the
/// package a consumer would receive. Slow by nature: one pack per class.</summary>
public sealed class PackageTests : IDisposable
{
    private readonly string _output = Path.Combine(
        Path.GetTempPath(), "aimock-pack-" + Guid.NewGuid().ToString("N"));

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Aimock.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private string Pack(string? version = null)
    {
        var arguments = $"pack src/Aimock -c Release --output \"{_output}\"";
        if (version is not null)
        {
            arguments += $" -p:Version={version}";
        }

        var start = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = RepoRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.True(process.ExitCode == 0, $"dotnet pack failed:\n{stdout}\n{stderr}");

        var package = Directory.GetFiles(_output, "*.nupkg");
        Assert.Single(package);
        return package[0];
    }

    /// <summary>The nuspec's metadata element, namespace-agnostic: the schema
    /// namespace changes between NuGet versions and none of it matters here.</summary>
    private static XElement Nuspec(string packagePath)
    {
        using var archive = ZipFile.OpenRead(packagePath);
        var entry = archive.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        using var stream = entry.Open();
        return XDocument.Load(stream).Descendants()
            .Single(e => e.Name.LocalName == "metadata");
    }

    private static XElement? Field(XElement metadata, string name) =>
        metadata.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    [Fact(DisplayName = "Packing for a version declares that version")]
    public void Packing_for_a_version_declares_that_version()
    {
        var package = Pack("9.9.9");

        var version = Field(Nuspec(package), "version")!.Value;

        Assert.Equal("9.9.9", version);
    }

    [Fact(DisplayName = "A packed package declares its license and carries a readme")]
    public void A_packed_package_declares_its_license_and_carries_a_readme()
    {
        var package = Pack();
        var metadata = Nuspec(package);

        var license = Field(metadata, "license")!;
        Assert.Equal("expression", license.Attribute("type")!.Value);
        Assert.Equal("MIT", license.Value);
        Assert.Equal("README.md", Field(metadata, "readme")!.Value);

        using var archive = ZipFile.OpenRead(package);
        Assert.Contains(archive.Entries, e => e.FullName == "README.md");
        Assert.Contains(archive.Entries, e => e.FullName == "LICENSE");
    }

    public void Dispose()
    {
        if (Directory.Exists(_output))
        {
            Directory.Delete(_output, recursive: true);
        }
    }
}
