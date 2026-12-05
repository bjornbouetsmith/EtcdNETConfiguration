using System;
using System.IO;
using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Tests.Services;

public sealed class EnvironmentRepositoryTests
{
    private const string BackupJson =
        """
        [
          {
            "Name": "Backup",
            "Servers": [
              "https://backup:2379"
            ]
          }
        ]
        """;

    [Fact]
    public void LoadReturnsMissingWithoutDataWhenDirectoryDoesNotExist()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(Path.Combine(directory.Path, "missing"));

        var result = repository.Load();

        Assert.False(result.Failed);
        Assert.False(result.LoadedFromBackup);
        Assert.Empty(result.Environments);
        Assert.Null(result.Message);
    }

    [Fact]
    public void FirstSaveCreatesFileWithoutBackup()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);

        var result = repository.Save([new Environment("Dev", ["https://localhost:2379"])]);

        Assert.True(result.Success);
        Assert.True(File.Exists(repository.EnvironmentsFilePath));
        Assert.False(File.Exists(repository.BackupFilePath));
        Assert.False(File.Exists(repository.EnvironmentsFilePath + ".tmp"));
    }

    [Fact]
    public void SaveCopiesPreviousFileToBackupBeforeOverwriting()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);

        Assert.True(repository.Save([new Environment("Dev", ["https://localhost:2379"])]).Success);
        Assert.True(repository.Save([new Environment("Prod", ["https://prod:2379"])]).Success);

        var loaded = repository.Load();
        var current = Assert.Single(loaded.Environments);
        Assert.Equal("Prod", current.Name);

        var backupContents = File.ReadAllText(repository.BackupFilePath);
        Assert.Contains("\"Dev\"", backupContents);
        Assert.Contains("\"Prod\"", File.ReadAllText(repository.EnvironmentsFilePath));
    }

    [Fact]
    public void SaveFailsWithoutOverwritingWhenBackupCannotBeCreated()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);

        var originalJson =
            """
            [
              {
                "Name": "Original",
                "Servers": []
              }
            ]
            """;
        File.WriteAllText(repository.EnvironmentsFilePath, originalJson);
        Directory.CreateDirectory(repository.BackupFilePath);

        var result = repository.Save([new Environment("Changed")]);

        Assert.False(result.Success);
        Assert.Contains("backup", result.ErrorMessage!);
        Assert.Equal(originalJson, File.ReadAllText(repository.EnvironmentsFilePath));
        Assert.False(File.Exists(repository.EnvironmentsFilePath + ".tmp"));
    }

    [Fact]
    public void LoadRestoresMissingFileFromBackupAndKeepsBackup()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);
        File.WriteAllText(repository.BackupFilePath, BackupJson);

        var result = repository.Load();

        Assert.True(result.LoadedFromBackup);
        Assert.False(result.Failed);
        Assert.Contains("missing", result.Message!);
        var environment = Assert.Single(result.Environments);
        Assert.Equal("Backup", environment.Name);
        Assert.True(File.Exists(repository.EnvironmentsFilePath));
        Assert.True(File.Exists(repository.BackupFilePath));

        var reloaded = repository.Load();
        Assert.False(reloaded.LoadedFromBackup);
        Assert.Equal("Backup", Assert.Single(reloaded.Environments).Name);
    }

    [Fact]
    public void LoadRestoresCorruptFileFromBackup()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);
        File.WriteAllText(repository.EnvironmentsFilePath, "{ this is not valid json");
        File.WriteAllText(repository.BackupFilePath, BackupJson);

        var result = repository.Load();

        Assert.True(result.LoadedFromBackup);
        Assert.False(result.Failed);
        Assert.Contains("backup", result.Message);
        Assert.Equal("Backup", Assert.Single(result.Environments).Name);

        var reloaded = repository.Load();
        Assert.False(reloaded.LoadedFromBackup);
        Assert.Equal("Backup", Assert.Single(reloaded.Environments).Name);
    }

    [Fact]
    public void LoadFailsWhenFileIsCorruptWithoutBackup()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);
        File.WriteAllText(repository.EnvironmentsFilePath, "not json");

        var result = repository.Load();

        Assert.True(result.Failed);
        Assert.False(result.LoadedFromBackup);
        Assert.Empty(result.Environments);
        Assert.Contains("Starting without environments", result.Message!);
    }

    [Fact]
    public void LoadFailsWhenFileAndBackupAreCorrupt()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);
        File.WriteAllText(repository.EnvironmentsFilePath, "not json");
        File.WriteAllText(repository.BackupFilePath, "also not json");

        var result = repository.Load();

        Assert.True(result.Failed);
        Assert.False(result.LoadedFromBackup);
        Assert.Empty(result.Environments);
        Assert.Contains("backup could not be read", result.Message!);
    }

    [Fact]
    public void SaveSanitizesNullEntries()
    {
        using var directory = new TempDirectory();
        var repository = new EnvironmentRepository(directory.Path);
        Directory.CreateDirectory(directory.Path);
        File.WriteAllText(
            repository.EnvironmentsFilePath,
            """
            [
              {
                "Name": "Dev",
                "Servers": [ null, "https://localhost:2379" ]
              }
            ]
            """);

        var result = repository.Load();

        Assert.False(result.Failed);
        var environment = Assert.Single(result.Environments);
        Assert.Equal(["https://localhost:2379"], environment.Servers);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "etcdconfiguration-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
