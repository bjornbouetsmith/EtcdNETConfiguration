using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Tests.Services;

public sealed class EnvironmentValidatorTests
{
    private static readonly Environment[] KnownEnvironments =
    [
        new("Dev"),
        new("Prod"),
    ];

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingName(string? name)
    {
        Assert.Equal("Name is required.", EnvironmentValidator.ValidateName(name, KnownEnvironments));
    }

    [Fact]
    public void RejectsDuplicateName()
    {
        Assert.Equal(
            "Name must be unique.",
            EnvironmentValidator.ValidateName("Prod", KnownEnvironments));
    }

    [Fact]
    public void NameComparisonIsCaseSensitive()
    {
        Assert.Null(EnvironmentValidator.ValidateName("prod", KnownEnvironments));
    }

    [Fact]
    public void AllowsCurrentNameWhileEditing()
    {
        Assert.Null(
            EnvironmentValidator.ValidateName("Prod", KnownEnvironments, currentName: "Prod"));
    }

    [Theory]
    [InlineData("http://localhost:2379")]
    [InlineData("https://127.0.0.1:2379")]
    [InlineData("https://etcd.example.com")]
    [InlineData("https://etcd.example.com/")]
    public void AcceptsHttpAndHttpsUrlsWithOptionalPort(string server)
    {
        Assert.Null(EnvironmentValidator.ValidateServer(server));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingServer(string? server)
    {
        Assert.Equal("Server is required.", EnvironmentValidator.ValidateServer(server));
    }

    [Theory]
    [InlineData("http://")]
    [InlineData("http://bad host:2379")]
    public void RejectsMalformedUrl(string server)
    {
        Assert.Equal(
            "Server must be a valid http or https URL.",
            EnvironmentValidator.ValidateServer(server));
    }

    [Theory]
    [InlineData("localhost:2379", "Server must use http or https.")]
    [InlineData("ftp://localhost:2379", "Server must use http or https.")]
    [InlineData("http://localhost:2379/path", "Server cannot contain a path.")]
    [InlineData("http://localhost:2379?query=1", "Server cannot contain a query or fragment.")]
    [InlineData("http://localhost:2379#fragment", "Server cannot contain a query or fragment.")]
    [InlineData("http://user:password@localhost:2379", "Server cannot contain user information.")]
    public void RejectsUnsupportedUrlParts(string server, string expectedError)
    {
        Assert.Equal(expectedError, EnvironmentValidator.ValidateServer(server));
    }
}
