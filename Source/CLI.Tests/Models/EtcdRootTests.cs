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

        Assert.Equal("/myroot", root.Root);
        Assert.Equal("/etcdnetconfiguration/roots/myroot", root.AbsoluteRoot);
    }

    [Fact]
    public void RelativeConstructorKeepsRootCasing()
    {
        var root = new EtcdRoot("/MyRoot");

        Assert.Equal("/MyRoot", root.Root);
        Assert.Equal("/etcdnetconfiguration/roots/MyRoot", root.AbsoluteRoot);
    }

    [Fact]
    public void RelativeConstructorAcceptsNestedRoot()
    {
        var root = new EtcdRoot("/team/app");

        Assert.Equal("/team/app", root.Root);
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

        Assert.Equal("/team/etcdnetconfiguration/roots", root.Root);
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

        Assert.Equal("/myroot", root.Root);
        Assert.Equal("/etcdnetconfiguration/roots/myroot", root.AbsoluteRoot);
    }

    [Fact]
    public void AbsoluteConstructorPreservesAbsoluteRootCasing()
    {
        var root = new EtcdRoot("/ETCDNETCONFIGURATION/ROOTS/MyRoot", "/myroot");

        Assert.Equal("/myroot", root.Root);
        Assert.Equal("/ETCDNETCONFIGURATION/ROOTS/MyRoot", root.AbsoluteRoot);
    }

    [Fact]
    public void AbsoluteConstructorAcceptsNestedRelativeRoot()
    {
        var root = new EtcdRoot("/etcdnetconfiguration/roots/team/app", "/team/app");

        Assert.Equal("/team/app", root.Root);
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
}
