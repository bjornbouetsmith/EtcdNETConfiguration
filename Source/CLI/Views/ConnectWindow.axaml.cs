using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Views;

/// <summary>
/// The dialog shown at startup for selecting the environment to connect to.
/// </summary>
public partial class ConnectWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly ConnectViewModel _viewModel;
    private bool _initialized;
    private bool _dialogOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectWindow"/> class.
    /// </summary>
    /// <param name="viewModel">The connect dialog view model.</param>
    /// <param name="services">The service provider used to create child dialogs.</param>
    public ConnectWindow(ConnectViewModel viewModel, IServiceProvider services)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _services = services ?? throw new ArgumentNullException(nameof(services));

        InitializeComponent();
        DataContext = _viewModel;
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Occurs when the user chooses to connect to an environment.
    /// </summary>
    public event EventHandler<Environment>? Connected;

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _viewModel.Reload();
        EnvironmentComboBox.Focus();

        if (!_viewModel.HasEnvironments)
        {
            Dispatcher.UIThread.Post(
                async void () => await ShowEditorAsync(EnvironmentEditMode.Create, null),
                DispatcherPriority.Background);
        }
    }

    private async void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (_dialogOpen)
        {
            return;
        }

        var modifiers = e.KeyModifiers;

        if (modifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.N)
        {
            e.Handled = true;
            await ShowEditorAsync(EnvironmentEditMode.Create, null);
            return;
        }

        if (modifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.E)
        {
            e.Handled = true;

            var environment = _viewModel.GetSelectedEnvironment();
            if (environment is not null)
            {
                await ShowEditorAsync(EnvironmentEditMode.Edit, environment);
            }

            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;

            var environment = _viewModel.GetSelectedEnvironment();
            if (environment is not null)
            {
                Connected?.Invoke(this, environment);
            }

            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    private async Task ShowEditorAsync(EnvironmentEditMode mode, Environment? environment)
    {
        _dialogOpen = true;

        try
        {
            var editor = _services.GetRequiredService<EnvironmentEditorWindow>();
            editor.Initialize(mode, environment);

            await editor.ShowDialog(this);
        }
        finally
        {
            _dialogOpen = false;
        }

        _viewModel.Reload();

        if (!_viewModel.HasEnvironments)
        {
            _viewModel.StatusMessage = "Create environment to connect";
        }

        EnvironmentComboBox.Focus();
    }
}
