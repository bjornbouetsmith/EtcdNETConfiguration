using System.Collections.Generic;
using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Tests.ViewModels;

public sealed class EnvironmentEditorViewModelTests
{
    [Fact]
    public void CommitNamePersistsAndEndsEditing()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev", ["https://dev:2379"])]);
        var viewModel = CreateEditViewModel(repository, "Dev");

        Assert.True(viewModel.BeginNameEdit());
        viewModel.Name = "Prod";
        Assert.True(viewModel.CommitName());

        Assert.False(viewModel.IsNameEditing);
        Assert.Null(viewModel.NameError);
        Assert.Equal(1, repository.SaveCount);
        Assert.Equal("Prod", Assert.Single(repository.LastSaved!).Name);
    }

    [Fact]
    public void CommitNameRejectsDuplicateAndKeepsEditing()
    {
        var repository = new FakeRepository(
        [
            new EtcdEnvironment("Dev"),
            new EtcdEnvironment("Prod"),
        ]);
        var viewModel = CreateEditViewModel(repository, "Dev");

        Assert.True(viewModel.BeginNameEdit());
        viewModel.Name = "Prod";
        Assert.False(viewModel.CommitName());

        Assert.True(viewModel.IsNameEditing);
        Assert.Equal("Name must be unique.", viewModel.NameError);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public void ValidationMessageExposesNameError()
    {
        var repository = new FakeRepository(
        [
            new EtcdEnvironment("Dev"),
            new EtcdEnvironment("Prod"),
        ]);
        var viewModel = CreateEditViewModel(repository, "Dev");

        Assert.True(viewModel.BeginNameEdit());
        viewModel.Name = "Prod";
        Assert.False(viewModel.CommitName());

        Assert.Equal("Name must be unique.", viewModel.ValidationMessage);
        Assert.True(viewModel.HasValidationError);
    }

    [Fact]
    public void ValidationMessageExposesServerError()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")]);
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = viewModel.AddServer();

        Assert.NotNull(row);
        row.Value = "not a url";
        Assert.False(viewModel.CommitServer(row));

        Assert.Equal("Server must be a valid http or https URL.", viewModel.ValidationMessage);
        Assert.True(viewModel.HasValidationError);

        row.Value = "https://dev:2379";
        Assert.True(viewModel.CommitServer(row));

        Assert.Null(viewModel.ValidationMessage);
        Assert.False(viewModel.HasValidationError);
    }

    [Fact]
    public void CommitNameDoesNotPersistUnchangedName()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")]);
        var viewModel = CreateEditViewModel(repository, "Dev");

        Assert.True(viewModel.BeginNameEdit());
        Assert.True(viewModel.CommitName());

        Assert.False(viewModel.IsNameEditing);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public void CommitNameFailureKeepsEditing()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")])
        {
            SaveResult = EnvironmentSaveResult.Failure("disk full"),
        };
        var viewModel = CreateEditViewModel(repository, "Dev");

        Assert.True(viewModel.BeginNameEdit());
        viewModel.Name = "Prod";
        Assert.False(viewModel.CommitName());

        Assert.True(viewModel.IsNameEditing);
        Assert.Equal("disk full", viewModel.StatusMessage);
        Assert.Equal("Prod", viewModel.Name);
    }

    [Fact]
    public void NewServerIsPersistedOnCommit()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")]);
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = viewModel.AddServer();

        Assert.NotNull(row);
        Assert.True(row.IsEditing);
        Assert.True(row.IsNew);

        row.Value = "https://dev:2379";
        Assert.True(viewModel.CommitServer(row));

        Assert.False(row.IsEditing);
        Assert.False(row.IsNew);
        Assert.Equal("https://dev:2379", row.PersistedValue);
        Assert.Equal(
            ["https://dev:2379"],
            Assert.Single(repository.LastSaved!).Servers);
    }

    [Fact]
    public void CancelNewServerRemovesRowWithoutSaving()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")]);
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = viewModel.AddServer();

        Assert.NotNull(row);
        row.Value = "https://dev:2379";
        Assert.True(viewModel.CancelServerEdit(row));

        Assert.Empty(viewModel.Servers);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public void CommitServerFailureKeepsEditMode()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev")])
        {
            SaveResult = EnvironmentSaveResult.Failure("disk full"),
        };
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = viewModel.AddServer();

        Assert.NotNull(row);
        row.Value = "https://dev:2379";
        Assert.False(viewModel.CommitServer(row));

        Assert.True(row.IsEditing);
        Assert.Equal("disk full", viewModel.StatusMessage);
        Assert.Equal("https://dev:2379", repository.LastSaved!.Single().Servers.Single());
    }

    [Fact]
    public void DeleteServerFailureKeepsRow()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev", ["https://dev:2379"])])
        {
            SaveResult = EnvironmentSaveResult.Failure("disk full"),
        };
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = Assert.Single(viewModel.Servers);

        Assert.False(viewModel.DeleteServer(row));

        Assert.Same(row, Assert.Single(viewModel.Servers));
        Assert.Equal("disk full", viewModel.StatusMessage);
    }

    [Fact]
    public void DeleteServerSuccessRemovesRow()
    {
        var repository = new FakeRepository(
            [new EtcdEnvironment("Dev", ["https://dev:2379", "https://dev2:2379"])]);
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = viewModel.Servers[0];

        Assert.True(viewModel.DeleteServer(row));

        Assert.Single(viewModel.Servers);
        Assert.Equal(
            ["https://dev2:2379"],
            repository.LastSaved!.Single().Servers);
    }

    [Fact]
    public void ServerRowsCannotBeDeletedWhileEditing()
    {
        var repository = new FakeRepository([new EtcdEnvironment("Dev", ["https://dev:2379"])]);
        var viewModel = CreateEditViewModel(repository, "Dev");
        var row = Assert.Single(viewModel.Servers);

        Assert.True(viewModel.BeginServerEdit(row));
        Assert.False(viewModel.CanDeleteServer(row));
    }

    private static EnvironmentEditorViewModel CreateEditViewModel(
        FakeRepository repository,
        string name)
    {
        return new EnvironmentEditorViewModel(
            repository,
            EnvironmentEditMode.Edit,
            new EtcdEnvironment(name));
    }

    private sealed class FakeRepository : IEnvironmentRepository
    {
        private readonly List<EtcdEnvironment> _environments;

        public FakeRepository(IEnumerable<EtcdEnvironment> environments)
        {
            _environments = environments.Select(environment => environment.Clone()).ToList();
        }

        public EnvironmentSaveResult SaveResult { get; init; } = EnvironmentSaveResult.Ok();

        public int SaveCount { get; private set; }

        public IReadOnlyList<EtcdEnvironment>? LastSaved { get; private set; }

        public EnvironmentLoadResult Load()
        {
            return EnvironmentLoadResult.Success(
                _environments.Select(environment => environment.Clone()).ToArray());
        }

        public EnvironmentSaveResult Save(IReadOnlyList<EtcdEnvironment> environments)
        {
            SaveCount++;
            LastSaved = environments.Select(environment => environment.Clone()).ToArray();
            return SaveResult;
        }
    }
}
