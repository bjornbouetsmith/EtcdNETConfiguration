using System;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.Tests.Models;

public sealed class EtcdRootTests
{
    private const string SourcePrefix = "/etcdnetconfiguration/roots";

    [Fact]
    public void RelativeConstructorSetsRootAndAbsoluteRoot()
    {
        var root = new EtcdRoot("/myroot");

        Assert.Equal("/myroot", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/myroot", root.AbsoluteRoot);
    }

    [Fact]
    public void RelativeConstructorKeepsRootCasing()
    {
        var root = new EtcdRoot("/MyRoot");

        Assert.Equal("/MyRoot", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/MyRoot", root.AbsoluteRoot);
    }

    [Fact]
    public void RelativeConstructorAcceptsNestedRoot()
    {
        var root = new EtcdRoot("/team/app");

        Assert.Equal("/team/app", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/team/app", root.AbsoluteRoot);
    }

    [Fact]
    public void RelativeConstructorRejectsRootThatIsOnlySlash()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot("/");
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains("Relative root cannot be '/'.", exception.Message);
    }

    [Fact]
    public void RelativeConstructorAllowsSourcePrefixThatIsNotAtTheStart()
    {
        var root = new EtcdRoot("/team/etcdnetconfiguration/roots");

        Assert.Equal("/team/etcdnetconfiguration/roots", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/team/etcdnetconfiguration/roots", root.AbsoluteRoot);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void RelativeConstructorRejectsNullOrWhitespace(string? relativeRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(relativeRoot!);
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains("Relative root cannot be null or whitespace.", exception.Message);
    }

    [Theory]
    [InlineData(SourcePrefix)]
    [InlineData(SourcePrefix + "/myroot")]
    [InlineData(SourcePrefix + "extra")]
    [InlineData("/ETCDNETCONFIGURATION/ROOTS/myroot")]
    [InlineData("/EtcdNetConfiguration/Roots/myroot")]
    public void RelativeConstructorRejectsRootsStartingWithSourcePrefix(string relativeRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(relativeRoot);
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains($"Relative root cannot start with '{SourcePrefix}'.", exception.Message);
    }

    [Theory]
    [InlineData("myroot")]
    [InlineData(" /myroot")]
    [InlineData("relative/root")]
    [InlineData("etcdnetconfiguration/roots/myroot")]
    public void RelativeConstructorRejectsRootsWithoutLeadingSlash(string relativeRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(relativeRoot);
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains("Relative root must start with '/'.", exception.Message);
    }

    [Fact]
    public void AbsoluteConstructorSetsRootAndAbsoluteRoot()
    {
        var root = new EtcdRoot("/etcdnetconfiguration/roots/myroot", "/myroot");

        Assert.Equal("/myroot", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/myroot", root.AbsoluteRoot);
    }

    [Fact]
    public void AbsoluteConstructorPreservesAbsoluteRootCasing()
    {
        var root = new EtcdRoot("/ETCDNETCONFIGURATION/ROOTS/MyRoot", "/myroot");

        Assert.Equal("/myroot", root.RelativeRoot);
        Assert.Equal("/ETCDNETCONFIGURATION/ROOTS/MyRoot", root.AbsoluteRoot);
    }

    [Fact]
    public void AbsoluteConstructorAcceptsNestedRelativeRoot()
    {
        var root = new EtcdRoot("/etcdnetconfiguration/roots/team/app", "/team/app");

        Assert.Equal("/team/app", root.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/team/app", root.AbsoluteRoot);
    }

    [Theory]
    [InlineData("/otherprefix/myroot")]
    [InlineData("/etcdnetconfiguration/myroot")]
    [InlineData("etcdnetconfiguration/roots/myroot")]
    [InlineData("")]
    public void AbsoluteConstructorRejectsAbsoluteRootWithoutSourcePrefix(string absoluteRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(absoluteRoot, "/myroot");
        });

        Assert.Equal("absoluteRoot", exception.ParamName);
        Assert.Contains($"Absolute root must start with '{SourcePrefix}'.", exception.Message);
    }

    [Theory]
    [InlineData("myroot")]
    [InlineData("")]
    [InlineData(" ")]
    public void AbsoluteConstructorRejectsRelativeRootWithoutLeadingSlash(string relativeRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(SourcePrefix + "/myroot", relativeRoot);
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains("Relative root must start with '/'.", exception.Message);
    }

    [Fact]
    public void AbsoluteConstructorRejectsRelativeRootThatIsOnlySlash()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(SourcePrefix + "/", "/");
        });

        Assert.Equal("relativeRoot", exception.ParamName);
        Assert.Contains("Relative root cannot be '/'.", exception.Message);
    }

    [Theory]
    [InlineData("/otherroot")]
    [InlineData("/myroot/child")]
    [InlineData("/myroo")]
    public void AbsoluteConstructorRejectsAbsoluteRootNotEndingWithRelativeRoot(string relativeRoot)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(SourcePrefix + "/myroot", relativeRoot);
        });

        Assert.Equal("absoluteRoot", exception.ParamName);
        Assert.Contains(
            $"Absolute root must end with the relative root '{relativeRoot}'.",
            exception.Message);
    }

    [Fact]
    public void AbsoluteConstructorChecksAbsoluteRootBeforeRelativeRoot()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot("/otherprefix/myroot", "myroot");
        });

        Assert.Equal("absoluteRoot", exception.ParamName);
    }

    [Theory]
    [InlineData("/otherprefix/myroot", "/myroot", "Absolute root must start with '/etcdnetconfiguration/roots'.")]
    [InlineData("/etcdnetconfiguration/roots-other/app", "/app", "Absolute root must be '/etcdnetconfiguration/roots' followed by the relative root '/app'.")]
    [InlineData("/etcdnetconfiguration/roots/team/app", "/app", "Absolute root must be '/etcdnetconfiguration/roots' followed by the relative root '/app'.")]
    public void AbsoluteConstructorRejectsAbsoluteRootNotMatchingSourcePrefixAndRelativeRoot(
        string absoluteRoot,
        string relativeRoot,
        string expectedMessage)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new EtcdRoot(absoluteRoot, relativeRoot);
        });

        Assert.Equal("absoluteRoot", exception.ParamName);
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Theory]
    [InlineData("/myroot")]
    [InlineData("/MyRoot")]
    [InlineData("/team/app")]
    [InlineData("/team/etcdnetconfiguration/roots")]
    public void TryValidateRelativeRoot_AcceptsValidRoot(string relativeRoot)
    {
        var isValid = EtcdRoot.TryValidate(relativeRoot, out var errorMessage);

        Assert.True(isValid);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData(null, "Relative root cannot be null or whitespace.")]
    [InlineData("", "Relative root cannot be null or whitespace.")]
    [InlineData(" ", "Relative root cannot be null or whitespace.")]
    [InlineData("/", "Relative root cannot be '/'.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", "Relative root cannot start with '/etcdnetconfiguration/roots'.")]
    [InlineData("/ETCDNETCONFIGURATION/ROOTS/myroot", "Relative root cannot start with '/etcdnetconfiguration/roots'.")]
    [InlineData("myroot", "Relative root must start with '/'.")]
    [InlineData(" /myroot", "Relative root must start with '/'.")]
    public void TryValidateRelativeRoot_RejectsInvalidRoot(string? relativeRoot, string expectedMessage)
    {
        var isValid = EtcdRoot.TryValidate(relativeRoot, out var errorMessage);

        Assert.False(isValid);
        Assert.Equal(expectedMessage, errorMessage);
    }

    [Theory]
    [InlineData("/etcdnetconfiguration/roots/myroot", "/myroot")]
    [InlineData("/etcdnetconfiguration/roots/MyRoot", "/MyRoot")]
    [InlineData("/ETCDNETCONFIGURATION/ROOTS/MyRoot", "/myroot")]
    [InlineData("/etcdnetconfiguration/roots/team/app", "/team/app")]
    public void TryValidateRoot_AcceptsValidRoot(string absoluteRoot, string relativeRoot)
    {
        var isValid = EtcdRoot.TryValidate(absoluteRoot, relativeRoot, out var errorMessage);

        Assert.True(isValid);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData("/otherprefix/myroot", "/myroot", "Absolute root must start with '/etcdnetconfiguration/roots'.")]
    [InlineData("", "/myroot", "Absolute root must start with '/etcdnetconfiguration/roots'.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", null, "Relative root cannot be null or whitespace.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", "myroot", "Relative root must start with '/'.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", "", "Relative root must start with '/'.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", "/", "Relative root cannot be '/'.")]
    [InlineData("/etcdnetconfiguration/roots/myroot", "/other", "Absolute root must end with the relative root '/other'.")]
    [InlineData("/etcdnetconfiguration/roots-other/app", "/app", "Absolute root must be '/etcdnetconfiguration/roots' followed by the relative root '/app'.")]
    [InlineData("/etcdnetconfiguration/roots/team/app", "/app", "Absolute root must be '/etcdnetconfiguration/roots' followed by the relative root '/app'.")]
    public void TryValidateRoot_RejectsInvalidRoot(
        string? absoluteRoot,
        string? relativeRoot,
        string expectedMessage)
    {
        var isValid = EtcdRoot.TryValidate(absoluteRoot, relativeRoot, out var errorMessage);

        Assert.False(isValid);
        Assert.Equal(expectedMessage, errorMessage);
    }
}
