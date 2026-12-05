using System.Text.Json.Nodes;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Tests.ViewModels;

public sealed class JsonRenderViewModelTests
{
    [Fact]
    public void RendersNestedJsonObject()
    {
        var viewModel = new JsonRenderViewModel(
        [
            new ConfigurationKeyValue("/domain/abc.com/somekey/nested1", "value1"),
            new ConfigurationKeyValue("/domain/abc.com/somekey/nested2", "value2"),
            new ConfigurationKeyValue("/domain/abc.com/someother", "value3"),
        ]);

        var expected = JsonNode.Parse(
            """
            {
              "domain": {
                "abc.com": {
                  "somekey": {
                    "nested1": "value1",
                    "nested2": "value2"
                  },
                  "someother": "value3"
                }
              }
            }
            """);

        var actual = JsonNode.Parse(viewModel.Json);

        Assert.True(JsonNode.DeepEquals(expected, actual));
    }

    [Fact]
    public void RendersEmptyObjectWhenThereAreNoEntries()
    {
        var viewModel = new JsonRenderViewModel([]);

        Assert.Equal("{}", viewModel.Json);
    }
}
