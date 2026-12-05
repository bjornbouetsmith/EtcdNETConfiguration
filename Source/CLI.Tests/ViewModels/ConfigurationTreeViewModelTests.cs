using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Tests.ViewModels;

public sealed class ConfigurationTreeViewModelTests
{
    [Fact]
    public void BuildsHierarchyFromSlashSeparatedKeys()
    {
        var viewModel = new ConfigurationTreeViewModel(
        [
            new ConfigurationKeyValue("/domain/abc.com/somekey/nested1", "value1"),
            new ConfigurationKeyValue("/domain/abc.com/somekey/nested2", "value2"),
            new ConfigurationKeyValue("/domain/abc.com/someother", "value3"),
        ]);

        var domain = Assert.Single(viewModel.Roots);
        Assert.Equal("domain", domain.Name);

        var abc = Assert.Single(domain.Children);
        Assert.Equal("abc.com", abc.Name);

        Assert.Collection(
            abc.Children,
            somekey =>
            {
                Assert.Equal("somekey", somekey.Name);
                Assert.Equal(
                    ["nested1 = value1", "nested2 = value2"],
                    somekey.Children.Select(child => child.DisplayText));
            },
            someother =>
            {
                Assert.Equal("someother", someother.Name);
                Assert.Equal("someother = value3", someother.DisplayText);
                Assert.True(someother.IsLeaf);
            });
    }

    [Fact]
    public void IgnoresLeadingSlashAndEmptySegments()
    {
        var viewModel = new ConfigurationTreeViewModel(
        [
            new ConfigurationKeyValue("/domain/abc.com/someother", "value3"),
            new ConfigurationKeyValue("domain//abc.com/somekey", "value4"),
        ]);

        var domain = Assert.Single(viewModel.Roots);
        var abc = Assert.Single(domain.Children);

        Assert.Equal(["somekey", "someother"], abc.Children.Select(child => child.Name));
        Assert.Equal(["somekey = value4", "someother = value3"], abc.Children.Select(child => child.DisplayText));
    }

    [Fact]
    public void SortsEveryLevelAscendingByKey()
    {
        var viewModel = new ConfigurationTreeViewModel(
        [
            new ConfigurationKeyValue("/z/bravo", "1"),
            new ConfigurationKeyValue("/a/zulu", "2"),
            new ConfigurationKeyValue("/z/alpha", "3"),
            new ConfigurationKeyValue("/a/alpha", "4"),
        ]);

        Assert.Equal(["a", "z"], viewModel.Roots.Select(root => root.Name));
        Assert.Equal(["alpha", "zulu"], viewModel.Roots[0].Children.Select(child => child.Name));
        Assert.Equal(["alpha", "bravo"], viewModel.Roots[1].Children.Select(child => child.Name));
    }
}
