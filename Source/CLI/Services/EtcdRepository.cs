using System;
using System.Collections.Generic;
using ROOT.Etcd.Configuration.CLI.Models;
using System.Threading;
using System.Threading.Tasks;

namespace ROOT.Etcd.Configuration.CLI.Services;

public interface IEtcdRepository
{
    /// <summary>
    /// Reads all configuration roots defines in the system.
    /// Only roots below <see cref="EtcdRoot.SourcePrefix"/> is returned
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<IReadOnlyCollection<EtcdRoot>> ReadRootsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves a configuration root to etcd.
    /// </summary>
    /// <param name="root">The configuration root to save.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SaveRootAsync(EtcdRoot root, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a configuration root from etcd.
    /// </summary>
    /// <param name="root">The configuration root to delete.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task DeleteRootAsync(EtcdRoot root, CancellationToken cancellationToken);
}

/// <summary>
/// Reads and writes etcd configuration roots
/// </summary>
public sealed class EtcdRepository : IEtcdRepository
{
    private readonly IEtcdClientFactory _clientFactory;
    private readonly EtcdOptions _options;

    public EtcdRepository(IEtcdClientFactory clientFactory, EtcdOptions options)
    {
        _clientFactory = clientFactory;
        _options = options;
    }

    /// <summary>
    /// Reads all configuration roots defines in the system.
    /// Only roots below <see cref="EtcdRoot.SourcePrefix"/> is returned
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<IReadOnlyCollection<EtcdRoot>> ReadRootsAsync(CancellationToken cancellationToken)
    {
        using var client = _clientFactory.CreateClient(_options);
        var response = await client.GetRangeAsync(EtcdRoot.SourcePrefix, cancellationToken: cancellationToken);
        var roots = new List<EtcdRoot>();
        foreach (var keyValue in response.Kvs)
        {
            var absoluteRoot = keyValue.Key.ToStringUtf8();
            var relativeRoot = keyValue.Value.ToStringUtf8();

            // Roots store their relative path as the value. Keys nested below a root
            // (normal configuration key/values) are not roots and must be ignored.
            if (string.IsNullOrWhiteSpace(relativeRoot) ||
                relativeRoot == "/" ||
                !relativeRoot.StartsWith('/') ||
                relativeRoot.StartsWith(EtcdRoot.SourcePrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.Equals(
                    absoluteRoot,
                    EtcdRoot.SourcePrefix + relativeRoot,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            roots.Add(new EtcdRoot(absoluteRoot, relativeRoot));
        }

        return roots;
    }

    /// <summary>
    /// Saves a configuration root to etcd.
    /// </summary>
    /// <param name="root">The configuration root to save.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task SaveRootAsync(EtcdRoot root, CancellationToken cancellationToken)
    {
        using var client = _clientFactory.CreateClient(_options);
        await client.PutAsync(root.AbsoluteRoot, root.Root, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deletes a configuration root from etcd.
    /// </summary>
    /// <param name="root">The configuration root to delete.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task DeleteRootAsync(EtcdRoot root, CancellationToken cancellationToken)
    {
        using var client = _clientFactory.CreateClient(_options);

        // The trailing slash limits the lookup to descendants of this root so a
        // sibling root such as "/application" is not treated as a child of "/app".
        var existingKeyValues = await client.GetRangeAsync(
            root.AbsoluteRoot + "/",
            cancellationToken: cancellationToken);
        if (existingKeyValues.Kvs.Count > 0)
        {
            throw new InvalidOperationException($"Cannot delete root '{root.Root}' because it contains keys. Delete the keys first.");
        }

        // Delete the exact root key. DeleteRangeAsync treats its argument as a prefix,
        // which would also delete sibling roots such as "/application".
        await client.DeleteAsync(root.AbsoluteRoot, cancellationToken: cancellationToken);
    }
}
