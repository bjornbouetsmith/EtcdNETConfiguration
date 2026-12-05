using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Supplies the environment list for the connect dialog.
/// </summary>
public sealed partial class ConnectViewModel : ObservableObject
{
    private readonly IEnvironmentRepository _repository;

    [ObservableProperty]
    private Environment? _selectedEnvironment;

    [ObservableProperty]
    private string? _statusMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectViewModel"/> class.
    /// </summary>
    /// <param name="repository">The repository used to load environments.</param>
    public ConnectViewModel(IEnvironmentRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// Gets the environments shown in the drop down.
    /// </summary>
    public ObservableCollection<Environment> Environments { get; } = [];

    private readonly string _shortcutText =
        "[CTRL]+[N] New / [CTRL]+[E] Edit / [ENTER] Connect / [ESC] Exit";

    /// <summary>
    /// Gets the keyboard shortcuts shown at the bottom of the dialog.
    /// </summary>
    public string Shortcuts => _shortcutText;

    /// <summary>
    /// Reloads the environments from disk and selects the first environment.
    /// </summary>
    /// <returns>The load result.</returns>
    public EnvironmentLoadResult Reload()
    {
        var result = _repository.Load();

        Environments.Clear();

        foreach (var environment in result.Environments)
        {
            Environments.Add(environment);
        }

        SelectedEnvironment = Environments.FirstOrDefault();
        StatusMessage = result.Message;

        return result;
    }

    /// <summary>
    /// Gets a value indicating whether at least one environment is available.
    /// </summary>
    public bool HasEnvironments => Environments.Count > 0;

    /// <summary>
    /// Gets the currently selected environment, or <see langword="null"/> when none is selected.
    /// </summary>
    /// <returns>The selected environment.</returns>
    public Environment? GetSelectedEnvironment()
    {
        return SelectedEnvironment;
    }
}
