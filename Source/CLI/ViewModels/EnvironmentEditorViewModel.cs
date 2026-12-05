using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Whether the environment editor is creating a new environment or editing an existing one.
/// </summary>
public enum EnvironmentEditMode
{
    /// <summary>
    /// Creating a new environment.
    /// </summary>
    Create,

    /// <summary>
    /// Editing an existing environment.
    /// </summary>
    Edit,
}

/// <summary>
/// Handles validation, editing and persistence for the create/edit environment dialog.
/// </summary>
public sealed partial class EnvironmentEditorViewModel : ObservableObject
{
    private readonly IEnvironmentRepository _repository;
    private List<Environment> _environments;
    private int _targetIndex = -1;
    private string _persistedName = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private bool _isNameEditing;

    [ObservableProperty]
    private string? _nameError;

    [ObservableProperty]
    private ServerRowViewModel? _selectedServer;

    [ObservableProperty]
    private string? _statusMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="EnvironmentEditorViewModel"/> class.
    /// </summary>
    /// <param name="repository">The repository used to load and persist environments.</param>
    /// <param name="mode">Whether a new environment is being created or one is being edited.</param>
    /// <param name="environment">The environment to edit. Ignored in create mode.</param>
    public EnvironmentEditorViewModel(
        IEnvironmentRepository repository,
        EnvironmentEditMode mode,
        Environment? environment)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        Mode = mode;
        Servers.CollectionChanged += OnServersCollectionChanged;

        var loadResult = _repository.Load();
        _environments = loadResult.Environments.Select(item => item.Clone()).ToList();
        StatusMessage = loadResult.Message;

        if (mode == EnvironmentEditMode.Edit && environment is not null)
        {
            _targetIndex = _environments.FindIndex(
                item => string.Equals(item.Name, environment.Name, StringComparison.Ordinal));

            if (_targetIndex < 0)
            {
                _environments.Add(environment.Clone());
                _targetIndex = _environments.Count - 1;
            }

            var target = _environments[_targetIndex];
            _persistedName = target.Name;
            Name = target.Name;

            foreach (var server in target.Servers)
            {
                Servers.Add(new ServerRowViewModel(server));
            }
        }
    }

    /// <summary>
    /// Gets the edit mode this dialog was opened with.
    /// </summary>
    public EnvironmentEditMode Mode { get; }

    /// <summary>
    /// Gets the window title for the dialog.
    /// </summary>
    public string Title => Mode == EnvironmentEditMode.Create ? "create environment" : "Edit environment";

    /// <summary>
    /// Gets the editable server rows.
    /// </summary>
    public ObservableCollection<ServerRowViewModel> Servers { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the name field is read-only.
    /// </summary>
    public bool IsNameReadOnly => !IsNameEditing;

    /// <summary>
    /// Gets a value indicating whether the name field has an error.
    /// </summary>
    public bool HasNameError => !string.IsNullOrEmpty(NameError);

    /// <summary>
    /// Gets the validation error to show above the shortcuts row, or <see langword="null"/> when all input is valid.
    /// </summary>
    public string? ValidationMessage =>
        NameError ?? Servers
            .Select(server => server.ErrorMessage)
            .FirstOrDefault(message => !string.IsNullOrEmpty(message));

    /// <summary>
    /// Gets a value indicating whether there is a validation error to show.
    /// </summary>
    public bool HasValidationError => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>
    /// Gets a value indicating whether any field or server row is in edit mode.
    /// </summary>
    public bool IsEditing => IsNameEditing || Servers.Any(server => server.IsEditing);

    /// <summary>
    /// Gets the context-sensitive keyboard shortcuts shown at the bottom of the dialog.
    /// </summary>
    public string Shortcuts => IsEditing
        ? "[ENTER] Save / [ESC] Cancel edit"
        : "[CTRL]+[N] New / [ENTER] Edit / [DEL] Delete / [ESC] Abort/Exit";

    /// <summary>
    /// Enters name edit mode.
    /// </summary>
    /// <returns><see langword="true"/> when the name field entered edit mode.</returns>
    public bool BeginNameEdit()
    {
        if (IsEditing)
        {
            return false;
        }

        NameError = null;
        StatusMessage = null;
        IsNameEditing = true;
        RaiseEditingChanged();

        return true;
    }

    /// <summary>
    /// Aborts name editing and restores the last persisted value.
    /// </summary>
    public void CancelNameEdit()
    {
        if (!IsNameEditing)
        {
            return;
        }

        Name = _persistedName;
        NameError = null;
        IsNameEditing = false;
        RaiseEditingChanged();
    }

    /// <summary>
    /// Validates and persists an edited name.
    /// </summary>
    /// <returns><see langword="true"/> when the name was committed or unchanged.</returns>
    public bool CommitName()
    {
        if (!IsNameEditing)
        {
            return false;
        }

        var trimmed = Name.Trim();

        if (_targetIndex >= 0 &&
            string.Equals(trimmed, _persistedName, StringComparison.Ordinal))
        {
            Name = trimmed;
            NameError = null;
            IsNameEditing = false;
            RaiseEditingChanged();
            return true;
        }

        var validationError = EnvironmentValidator.ValidateName(trimmed, _environments, _persistedName);
        if (validationError is not null)
        {
            NameError = validationError;
            return false;
        }

        var candidate = _environments.Select(item => item.Clone()).ToList();
        var targetIndex = _targetIndex;

        if (targetIndex < 0)
        {
            candidate.Add(new Environment(trimmed));
            targetIndex = candidate.Count - 1;
        }
        else
        {
            candidate[targetIndex].Name = trimmed;
        }

        var saveResult = _repository.Save(candidate);
        if (!saveResult.Success)
        {
            StatusMessage = saveResult.ErrorMessage;
            return false;
        }

        _environments = candidate;
        _targetIndex = targetIndex;
        _persistedName = trimmed;
        Name = trimmed;
        NameError = null;
        StatusMessage = null;
        IsNameEditing = false;
        RaiseEditingChanged();

        return true;
    }

    /// <summary>
    /// Adds a new server row and places it in edit mode.
    /// </summary>
    /// <returns>The new row, or <see langword="null"/> when another field is already being edited.</returns>
    public ServerRowViewModel? AddServer()
    {
        if (IsEditing)
        {
            return null;
        }

        var row = new ServerRowViewModel(string.Empty, isNew: true);
        Servers.Add(row);
        SelectedServer = row;
        row.IsEditing = true;
        StatusMessage = null;
        RaiseEditingChanged();

        return row;
    }

    /// <summary>
    /// Enters edit mode for a server row.
    /// </summary>
    /// <param name="row">The row to edit.</param>
    /// <returns><see langword="true"/> when the row entered edit mode.</returns>
    public bool BeginServerEdit(ServerRowViewModel? row)
    {
        if (row is null || IsEditing || !Servers.Contains(row))
        {
            return false;
        }

        row.ErrorMessage = null;
        row.IsEditing = true;
        SelectedServer = row;
        StatusMessage = null;
        RaiseEditingChanged();

        return true;
    }

    /// <summary>
    /// Validates and persists an edited server row.
    /// </summary>
    /// <param name="row">The row to commit.</param>
    /// <returns><see langword="true"/> when the row was committed or unchanged.</returns>
    public bool CommitServer(ServerRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (!row.IsEditing)
        {
            return false;
        }

        var trimmed = row.Value.Trim();

        if (!row.IsNew &&
            string.Equals(trimmed, row.PersistedValue, StringComparison.Ordinal))
        {
            row.Value = trimmed;
            row.ErrorMessage = null;
            row.IsEditing = false;
            RaiseEditingChanged();
            return true;
        }

        var validationError = EnvironmentValidator.ValidateServer(trimmed);
        if (validationError is not null)
        {
            row.ErrorMessage = validationError;
            return false;
        }

        if (_targetIndex < 0)
        {
            row.ErrorMessage = "Save the environment name before adding servers.";
            return false;
        }

        var rowIndex = Servers.IndexOf(row);
        if (rowIndex < 0)
        {
            return false;
        }

        var candidate = _environments.Select(item => item.Clone()).ToList();
        var target = candidate[_targetIndex];

        if (row.IsNew)
        {
            target.Servers.Add(trimmed);
        }
        else
        {
            if (rowIndex >= target.Servers.Count)
            {
                target.Servers.Add(trimmed);
            }
            else
            {
                target.Servers[rowIndex] = trimmed;
            }
        }

        var saveResult = _repository.Save(candidate);
        if (!saveResult.Success)
        {
            StatusMessage = saveResult.ErrorMessage;
            return false;
        }

        _environments = candidate;
        row.Value = trimmed;
        row.PersistedValue = trimmed;
        row.IsNew = false;
        row.ErrorMessage = null;
        row.IsEditing = false;
        StatusMessage = null;
        RaiseEditingChanged();

        return true;
    }

    /// <summary>
    /// Aborts server editing and removes the row when it was never persisted.
    /// </summary>
    /// <param name="row">The row to cancel.</param>
    /// <returns><see langword="true"/> when the row was a new row and was removed.</returns>
    public bool CancelServerEdit(ServerRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (!row.IsEditing)
        {
            return false;
        }

        var removedNewRow = row.IsNew;

        if (removedNewRow)
        {
            Servers.Remove(row);
            SelectedServer = null;
        }
        else
        {
            row.Value = row.PersistedValue ?? string.Empty;
            row.ErrorMessage = null;
            row.IsEditing = false;
            SelectedServer = row;
        }

        RaiseEditingChanged();

        return removedNewRow;
    }

    /// <summary>
    /// Deletes a server row. The row is only removed after the change is persisted.
    /// </summary>
    /// <param name="row">The row to delete.</param>
    /// <returns><see langword="true"/> when the row was deleted.</returns>
    public bool DeleteServer(ServerRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (IsEditing || _targetIndex < 0)
        {
            return false;
        }

        var rowIndex = Servers.IndexOf(row);
        if (rowIndex < 0)
        {
            return false;
        }

        var candidate = _environments.Select(item => item.Clone()).ToList();
        var servers = candidate[_targetIndex].Servers;

        if (rowIndex >= servers.Count)
        {
            return false;
        }

        servers.RemoveAt(rowIndex);

        var saveResult = _repository.Save(candidate);
        if (!saveResult.Success)
        {
            StatusMessage = saveResult.ErrorMessage;
            return false;
        }

        _environments = candidate;
        Servers.RemoveAt(rowIndex);
        SelectedServer = Servers.Count == 0
            ? null
            : Servers[Math.Min(rowIndex, Servers.Count - 1)];
        StatusMessage = null;

        return true;
    }

    /// <summary>
    /// Gets a value indicating whether a server row can be deleted.
    /// </summary>
    /// <param name="row">The row to check.</param>
    /// <returns><see langword="true"/> when the row can be deleted.</returns>
    public bool CanDeleteServer(ServerRowViewModel? row)
    {
        return row is not null && !IsEditing && !row.IsNew && Servers.Contains(row);
    }

    private void RaiseEditingChanged()
    {
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsNameReadOnly));
        OnPropertyChanged(nameof(Shortcuts));
    }

    private void RaiseValidationMessageChanged()
    {
        OnPropertyChanged(nameof(ValidationMessage));
        OnPropertyChanged(nameof(HasValidationError));
    }

    private void OnServersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (ServerRowViewModel row in e.OldItems)
            {
                row.PropertyChanged -= OnServerPropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (ServerRowViewModel row in e.NewItems)
            {
                row.PropertyChanged += OnServerPropertyChanged;
            }
        }

        RaiseValidationMessageChanged();
    }

    private void OnServerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ServerRowViewModel.ErrorMessage))
        {
            RaiseValidationMessageChanged();
        }
    }

    partial void OnNameErrorChanged(string? value)
    {
        OnPropertyChanged(nameof(HasNameError));
        RaiseValidationMessageChanged();
    }

    partial void OnIsNameEditingChanged(bool value)
    {
        RaiseEditingChanged();
    }
}
