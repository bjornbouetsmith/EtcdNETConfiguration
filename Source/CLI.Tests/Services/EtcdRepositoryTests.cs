using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI.Tests.Services;

public sealed class EtcdRepositoryTests : IntegrationTestBase, IAsyncLifetime
{
    private const string RootsPrefix = "/etcdnetconfiguration/roots";
    private const string RootsPrefixWithSlash = RootsPrefix + "/";

    public EtcdRepositoryTests(ITestOutputHelper testOutputHelper)
        : base(testOutputHelper)
    {
    }

    public async ValueTask InitializeAsync()
    {
        var containerUp = await StartEtcdContainer(TestContext.Current.CancellationToken);
        Assert.True(containerUp);

        await CleanRootsAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await CleanRootsAsync();
    }

    [Fact, Trait("Category", "Integration")]
    public async Task SaveRootAsync_WritesRootKeyWithRelativeRootAsValue()
    {
        var root = new EtcdRoot("/team/app");
        var repository = CreateRepository();

        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        var keyValue = Assert.Single(response.Kvs);
        Assert.Equal("/etcdnetconfiguration/roots/team/app", keyValue.Key.ToStringUtf8());
        Assert.Equal("/team/app", keyValue.Value.ToStringUtf8());
    }

    [Fact, Trait("Category", "Integration")]
    public async Task SaveRootAsync_OverwritesExistingRootValue()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        using var client = CreateClient();

        await client.PutAsync(root.AbsoluteRoot!, "/stale", cancellationToken: TestContext.Current.CancellationToken);
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        var keyValue = Assert.Single(response.Kvs);
        Assert.Equal("/app", keyValue.Value.ToStringUtf8());
    }

    [Theory, Trait("Category", "Integration")]
    [InlineData("/MyRoot")]
    [InlineData("/Team/App")]
    public async Task SaveRootAsync_PreservesRootCasing(string relativeRoot)
    {
        var root = new EtcdRoot(relativeRoot);
        var repository = CreateRepository();

        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        var keyValue = Assert.Single(response.Kvs);
        Assert.Equal(relativeRoot, keyValue.Key.ToStringUtf8()[RootsPrefix.Length..]);
        Assert.Equal(relativeRoot, keyValue.Value.ToStringUtf8());
    }

    [Fact, Trait("Category", "Integration")]
    public async Task SaveRootAsync_WithCanceledToken_DoesNotWriteRoot()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        await AssertCanceledAsync(() => repository.SaveRootAsync(root, cancellationTokenSource.Token));

        using var client = CreateClient();
        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(response.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_ReturnsEmptyWhenNoRootsExist()
    {
        var repository = CreateRepository();

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(roots);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_ReturnsSavedRoot()
    {
        var root = new EtcdRoot("/myroot");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        var actual = Assert.Single(roots);
        Assert.Equal("/myroot", actual.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/myroot", actual.AbsoluteRoot);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_ReturnsMultipleRoots()
    {
        var repository = CreateRepository();
        var first = new EtcdRoot("/alpha");
        var second = new EtcdRoot("/team/beta");
        await repository.SaveRootAsync(first, TestContext.Current.CancellationToken);
        await repository.SaveRootAsync(second, TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        Assert.Equal(
            ["/alpha", "/team/beta"],
            roots.Select(root => root.RelativeRoot).OrderBy(root => root, StringComparer.Ordinal).ToArray());
        Assert.Contains(roots, root => root.AbsoluteRoot == "/etcdnetconfiguration/roots/alpha");
        Assert.Contains(roots, root => root.AbsoluteRoot == "/etcdnetconfiguration/roots/team/beta");
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_PreservesRootCasing()
    {
        var root = new EtcdRoot("/Team/App");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        var actual = Assert.Single(roots);
        Assert.Equal("/Team/App", actual.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/Team/App", actual.AbsoluteRoot);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_IgnoresKeysOutsideRootsPrefix()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        const string outsideRootKey = "/other/root";
        await client.PutAsync(outsideRootKey, "/other/root", cancellationToken: TestContext.Current.CancellationToken);

        try
        {
            var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

            var actual = Assert.Single(roots);
            Assert.Equal("/app", actual.RelativeRoot);
        }
        finally
        {
            await client.DeleteAsync(outsideRootKey, cancellationToken: TestContext.Current.CancellationToken);
        }
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_IgnoresChildKeyValuesStoredUnderARoot()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        await client.PutAsync(
            root.AbsoluteRoot + "/database/host",
            "localhost",
            cancellationToken: TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        var actual = Assert.Single(roots);
        Assert.Equal("/app", actual.RelativeRoot);
        Assert.Equal(root.AbsoluteRoot, actual.AbsoluteRoot);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_IgnoresNestedChildKeysOfNestedRoot()
    {
        var root = new EtcdRoot("/team/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        await client.PutAsync(
            root.AbsoluteRoot + "/database/host",
            "localhost",
            cancellationToken: TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        var actual = Assert.Single(roots);
        Assert.Equal("/team/app", actual.RelativeRoot);
        Assert.Equal("/etcdnetconfiguration/roots/team/app", actual.AbsoluteRoot);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_IgnoresKeysWhoseValueIsNotARootPath()
    {
        var repository = CreateRepository();
        using var client = CreateClient();
        await client.PutAsync(
            RootsPrefixWithSlash + "orphan",
            "not-a-root",
            cancellationToken: TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(roots);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_DeletesEmptyRoot()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        await repository.DeleteRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(response.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_ThrowsWhenRootContainsConfiguration()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var childKey = root.RelativeRoot + "/database/host";
        await client.PutAsync(childKey, "localhost", cancellationToken: TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.DeleteRootAsync(root, TestContext.Current.CancellationToken));

        Assert.Contains("/app", exception.Message);
        var rootResponse = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(rootResponse.Kvs);
        var childResponse = await client.GetAsync(childKey, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(childResponse.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_DoesNotTreatSimilarlyPrefixedSiblingAsChild()
    {
        var root = new EtcdRoot("/app");
        var sibling = new EtcdRoot("/application");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);
        await repository.SaveRootAsync(sibling, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var siblingChildKey = sibling.AbsoluteRoot + "/database/host";
        await client.PutAsync(siblingChildKey, "localhost", cancellationToken: TestContext.Current.CancellationToken);

        await repository.DeleteRootAsync(root, TestContext.Current.CancellationToken);

        var rootResponse = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(rootResponse.Kvs);
        var siblingResponse = await client.GetAsync(sibling.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(siblingResponse.Kvs);
        var siblingChildResponse = await client.GetAsync(siblingChildKey, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(siblingChildResponse.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_DoesNotDeleteSimilarlyPrefixedSiblingRoot()
    {
        var root = new EtcdRoot("/app");
        var sibling = new EtcdRoot("/application");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);
        await repository.SaveRootAsync(sibling, TestContext.Current.CancellationToken);

        await repository.DeleteRootAsync(root, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var rootResponse = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(rootResponse.Kvs);
        var siblingResponse = await client.GetAsync(sibling.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(siblingResponse.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_WhenRootDoesNotExist_DoesNotThrow()
    {
        var repository = CreateRepository();

        await repository.DeleteRootAsync(new EtcdRoot("/missing"), TestContext.Current.CancellationToken);

        using var client = CreateClient();
        var response = await client.GetAsync(
            RootsPrefix + "/missing",
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.Empty(response.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task DeleteRootAsync_WithCanceledToken_DoesNotDeleteRoot()
    {
        var root = new EtcdRoot("/app");
        var repository = CreateRepository();
        await repository.SaveRootAsync(root, TestContext.Current.CancellationToken);
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        await AssertCanceledAsync(() => repository.DeleteRootAsync(root, cancellationTokenSource.Token));

        using var client = CreateClient();
        var response = await client.GetAsync(root.AbsoluteRoot!, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(response.Kvs);
    }

    [Fact, Trait("Category", "Integration")]
    public async Task ReadRootsAsync_WhenSkippingInvalidRoot_LogsWarningWithErrorMessage()
    {
        var logger = new TestLogger<EtcdRepository>();
        var repository = CreateRepository(logger);
        var validRoot = new EtcdRoot("/app");
        await repository.SaveRootAsync(validRoot, TestContext.Current.CancellationToken);

        using var client = CreateClient();
        const string invalidKey = RootsPrefix + "/team/app";
        await client.PutAsync(invalidKey, "/app", cancellationToken: TestContext.Current.CancellationToken);

        var roots = await repository.ReadRootsAsync(TestContext.Current.CancellationToken);

        var actual = Assert.Single(roots);
        Assert.Equal("/app", actual.RelativeRoot);
        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Contains(invalidKey, warning.Message);
        Assert.Contains(
            $"Absolute root must be '{RootsPrefix}' followed by the relative root '/app'.",
            warning.Message);
    }

    private static EtcdRepository CreateRepository(ILogger<EtcdRepository>? logger = null)
    {
        return new EtcdRepository(
            new EtcdClientFactory(),
            new EtcdOptions
            {
                EndPoints = EtcdServer
            },
            logger ?? NullLogger<EtcdRepository>.Instance);
    }

    private static async Task CleanRootsAsync()
    {
        using var client = CreateClient();
        var response = await client.GetRangeAsync(
            RootsPrefixWithSlash,
            cancellationToken: TestContext.Current.CancellationToken);
        foreach (var keyValue in response.Kvs)
        {
            await client.DeleteAsync(
                keyValue.Key.ToStringUtf8(),
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await client.DeleteAsync(RootsPrefix, cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task AssertCanceledAsync(Func<Task> action)
    {
        var exception = await Record.ExceptionAsync(action);
        Assert.True(
            exception is OperationCanceledException or RpcException { StatusCode: StatusCode.Cancelled },
            $"Expected the operation to be canceled but got: {exception}");
    }
}
