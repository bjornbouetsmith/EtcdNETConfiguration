using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ROOT.Etcd.Configuration.CLI.Models;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
/// Loads and persists environments on disk.
/// </summary>
public interface IEnvironmentRepository
{
    /// <summary>
    /// Loads environments from disk, recovering from the backup file when necessary.
    /// </summary>
    /// <returns>The loaded environments and any message that should be shown to the user.</returns>
    EnvironmentLoadResult Load();

    /// <summary>
    /// Persists the supplied environments, first copying the existing file to the backup file.
    /// </summary>
    /// <param name="environments">The complete set of environments to persist.</param>
    /// <returns>The result of the save operation.</returns>
    EnvironmentSaveResult Save(IReadOnlyList<Environment> environments);
}

/// <summary>
/// The result of loading environments.
/// </summary>
public sealed class EnvironmentLoadResult
{
    private EnvironmentLoadResult(
        IReadOnlyList<Environment> environments,
        string? message,
        bool loadedFromBackup,
        bool failed)
    {
        Environments = environments;
        Message = message;
        LoadedFromBackup = loadedFromBackup;
        Failed = failed;
    }

    /// <summary>
    /// Gets the loaded environments. This is empty when loading failed.
    /// </summary>
    public IReadOnlyList<Environment> Environments { get; }

    /// <summary>
    /// Gets a message that should be shown to the user, if any.
    /// </summary>
    public string? Message { get; }

    /// <summary>
    /// Gets a value indicating whether the environments were restored from the backup file.
    /// </summary>
    public bool LoadedFromBackup { get; }

    /// <summary>
    /// Gets a value indicating whether loading failed and no data could be restored.
    /// </summary>
    public bool Failed { get; }

    /// <summary>
    /// Creates a successful result that did not use the backup file.
    /// </summary>
    /// <param name="environments">The loaded environments.</param>
    /// <returns>The load result.</returns>
    public static EnvironmentLoadResult Success(IReadOnlyList<Environment> environments)
    {
        return new EnvironmentLoadResult(environments, null, false, false);
    }

    /// <summary>
    /// Creates a result that was restored from the backup file.
    /// </summary>
    /// <param name="environments">The loaded environments.</param>
    /// <param name="message">A message describing the recovery.</param>
    /// <returns>The load result.</returns>
    public static EnvironmentLoadResult Restored(IReadOnlyList<Environment> environments, string message)
    {
        return new EnvironmentLoadResult(environments, message, true, false);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="message">A message describing the failure.</param>
    /// <returns>The load result.</returns>
    public static EnvironmentLoadResult Failure(string message)
    {
        return new EnvironmentLoadResult([], message, false, true);
    }

    /// <summary>
    /// Creates a result for a configuration directory that does not exist yet.
    /// </summary>
    /// <returns>The load result.</returns>
    public static EnvironmentLoadResult Missing()
    {
        return new EnvironmentLoadResult([], null, false, false);
    }
}

/// <summary>
/// The result of persisting environments.
/// </summary>
public sealed class EnvironmentSaveResult
{
    private EnvironmentSaveResult(bool success, string? errorMessage)
    {
        Success = success;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Gets a value indicating whether the environments were persisted.
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// Gets the error that prevented persistence, if any.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <returns>The save result.</returns>
    public static EnvironmentSaveResult Ok()
    {
        return new EnvironmentSaveResult(true, null);
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="message">A message describing the failure.</param>
    /// <returns>The save result.</returns>
    public static EnvironmentSaveResult Failure(string message)
    {
        return new EnvironmentSaveResult(false, message);
    }
}

/// <summary>
/// The default file-system implementation of <see cref="IEnvironmentRepository"/>.
/// </summary>
public sealed class EnvironmentRepository : IEnvironmentRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _directory;

    /// <summary>
    /// Initializes a new instance of the <see cref="EnvironmentRepository"/> class
    /// using the platform default configuration directory.
    /// </summary>
    public EnvironmentRepository()
        : this(EnvironmentPaths.GetConfigurationDirectory())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EnvironmentRepository"/> class
    /// using an explicit configuration directory.
    /// </summary>
    /// <param name="directory">The directory that contains <c>environments.json</c>.</param>
    public EnvironmentRepository(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    /// <summary>
    /// Gets the full path to the environments file.
    /// </summary>
    public string EnvironmentsFilePath => Path.Combine(_directory, "environments.json");

    /// <summary>
    /// Gets the full path to the backup file.
    /// </summary>
    public string BackupFilePath => Path.Combine(_directory, "environments.json.bak");

    /// <inheritdoc />
    public EnvironmentLoadResult Load()
    {
        if (!Directory.Exists(_directory))
        {
            return EnvironmentLoadResult.Missing();
        }

        var environmentsExist = File.Exists(EnvironmentsFilePath);
        var backupExists = File.Exists(BackupFilePath);

        if (!environmentsExist)
        {
            return backupExists ? RestoreFromBackup() : EnvironmentLoadResult.Missing();
        }

        try
        {
            return EnvironmentLoadResult.Success(ReadFile(EnvironmentsFilePath));
        }
        catch (Exception exception) when (IsLoadException(exception))
        {
            if (!backupExists)
            {
                return EnvironmentLoadResult.Failure(
                    $"Could not load environments.json: {exception.Message} Starting without environments.");
            }

            try
            {
                var environments = ReadFile(BackupFilePath);
                var restoreMessage = TryPersistRestoredBackup(environments);

                return EnvironmentLoadResult.Restored(
                    environments,
                    "environments.json could not be read. The backup file was loaded instead." +
                    restoreMessage);
            }
            catch (Exception backupException) when (IsLoadException(backupException))
            {
                return EnvironmentLoadResult.Failure(
                    "environments.json and its backup could not be read. Starting without environments.");
            }
        }
    }

    /// <inheritdoc />
    public EnvironmentSaveResult Save(IReadOnlyList<Environment> environments)
    {
        ArgumentNullException.ThrowIfNull(environments);

        try
        {
            Directory.CreateDirectory(_directory);

            if (File.Exists(EnvironmentsFilePath))
            {
                try
                {
                    File.Copy(EnvironmentsFilePath, BackupFilePath, overwrite: true);
                }
                catch (Exception exception) when (IsLoadException(exception))
                {
                    return EnvironmentSaveResult.Failure(
                        $"Could not create the backup file. Changes were not saved: {exception.Message}");
                }
            }

            WriteAtomically(environments, EnvironmentsFilePath);
            return EnvironmentSaveResult.Ok();
        }
        catch (Exception exception) when (IsLoadException(exception))
        {
            return EnvironmentSaveResult.Failure($"Could not save environments: {exception.Message}");
        }
    }

    private static bool IsLoadException(Exception exception)
    {
        return exception is IOException
            or UnauthorizedAccessException
            or NotSupportedException
            or System.Security.SecurityException
            or JsonException;
    }

    private EnvironmentLoadResult RestoreFromBackup()
    {
        try
        {
            var environments = ReadFile(BackupFilePath);
            var restoreMessage = TryPersistRestoredBackup(environments);

            return EnvironmentLoadResult.Restored(
                environments,
                "environments.json was missing. The backup file was loaded instead." + restoreMessage);
        }
        catch (Exception exception) when (IsLoadException(exception))
        {
            return EnvironmentLoadResult.Failure(
                "environments.json was missing and the backup file could not be read. " +
                "Starting without environments.");
        }
    }

    private string TryPersistRestoredBackup(IReadOnlyList<Environment> environments)
    {
        try
        {
            WriteAtomically(environments, EnvironmentsFilePath);
            return string.Empty;
        }
        catch (Exception exception) when (IsLoadException(exception))
        {
            return $" The restored environments could not be written back to disk: {exception.Message}";
        }
    }

    private static Environment[] ReadFile(string path)
    {
        var json = File.ReadAllText(path);
        var environments = JsonSerializer.Deserialize<List<Environment>>(json, JsonOptions);

        if (environments is null)
        {
            throw new JsonException("The environments file did not contain a JSON list.");
        }

        return environments.Select(Sanitize).ToArray();
    }

    private static Environment Sanitize(Environment environment)
    {
        return new Environment(
            environment.Name ?? string.Empty,
            (environment.Servers ?? []).Where(server => server is not null));
    }

    private static void WriteAtomically(IReadOnlyList<Environment> environments, string path)
    {
        var temporaryPath = path + ".tmp";

        try
        {
            var json = JsonSerializer.Serialize(environments, JsonOptions);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
