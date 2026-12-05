using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Iciclecreek.Avalonia.WindowManager;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Services;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Views;

/// <summary>
/// Dialog for creating and editing environments.
/// </summary>
public partial class EnvironmentEditorWindow : ManagedWindow
{
    private readonly IEnvironmentRepository _repository;
    private EnvironmentEditorViewModel? _viewModel;
    private bool _confirmationOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="EnvironmentEditorWindow"/> class.
    /// </summary>
    /// <param name="repository">The repository used by the editor view model.</param>
    public EnvironmentEditorWindow(IEnvironmentRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));

        InitializeComponent();
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Initializes the editor for the requested mode and environment.
    /// </summary>
    /// <param name="mode">Whether an environment is created or edited.</param>
    /// <param name="environment">The environment to edit, or <see langword="null"/> when creating.</param>
    public void Initialize(EnvironmentEditMode mode, Environment? environment)
    {
        _viewModel = new EnvironmentEditorViewModel(_repository, mode, environment);
        DataContext = _viewModel;
        Title = _viewModel.Title;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ServersList.SelectedIndex = -1;
        Dispatcher.UIThread.Post(
            () => NameTextBox.Focus(),
            DispatcherPriority.Background);
    }

    private async void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        var viewModel = _viewModel;
        if (viewModel is null || _confirmationOpen)
        {
            return;
        }

        if (viewModel.IsEditing)
        {
            await HandleEditingKeyAsync(viewModel, e);
            return;
        }

        if ((e.Key == Key.Tab || e.Key == Key.Down) && NameTextBox.IsKeyboardFocusWithin)
        {
            e.Handled = true;

            if (viewModel.Servers.Count > 0)
            {
                FocusServer(viewModel.Servers[0]);
            }
            else
            {
                ServersList.Focus();
            }

            return;
        }

        if (e.Key == Key.Tab && ServersList.IsFocused)
        {
            e.Handled = true;
            NameTextBox.Focus();
            return;
        }

        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.N)
        {
            e.Handled = true;
            var row = viewModel.AddServer();

            if (row is not null)
            {
                FocusServerEditor(row);
            }

            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
            return;
        }

        if (e.Key == Key.Enter)
        {
            if (NameTextBox.IsKeyboardFocusWithin || NameTextBox.IsFocused)
            {
                e.Handled = true;

                if (viewModel.BeginNameEdit())
                {
                    NameTextBox.Focus();
                    NameTextBox.SelectAll();
                }
            }
            else if (ServersList.SelectedItem is ServerRowViewModel row &&
                     viewModel.BeginServerEdit(row))
            {
                e.Handled = true;
                FocusServerEditor(row);
            }

            return;
        }

        if (e.Key == Key.Delete &&
            ServersList.SelectedItem is ServerRowViewModel selectedRow &&
            viewModel.CanDeleteServer(selectedRow))
        {
            e.Handled = true;
            await DeleteServerAsync(viewModel, selectedRow);
        }
    }

    private async Task HandleEditingKeyAsync(EnvironmentEditorViewModel viewModel, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.N)
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;

            if (viewModel.IsNameEditing)
            {
                viewModel.CommitName();
                NameTextBox.Focus();
                return;
            }

            var row = viewModel.Servers.FirstOrDefault(server => server.IsEditing);
            if (row is not null && viewModel.CommitServer(row))
            {
                FocusServer(row);
            }

            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;

            if (viewModel.IsNameEditing)
            {
                viewModel.CancelNameEdit();
                NameTextBox.Focus();
                return;
            }

            var row = viewModel.Servers.FirstOrDefault(server => server.IsEditing);
            if (row is null)
            {
                return;
            }

            var removedNewRow = viewModel.CancelServerEdit(row);

            if (removedNewRow)
            {
                NameTextBox.Focus();
            }
            else
            {
                FocusServer(row);
            }
        }

        await Task.CompletedTask;
    }

    private async Task DeleteServerAsync(EnvironmentEditorViewModel viewModel, ServerRowViewModel row)
    {
        _confirmationOpen = true;

        bool confirmed;

        try
        {
            confirmed = await ConfirmationWindow.ShowAsync(
                this,
                "Delete server",
                $"Delete server '{row.Value}'?");
        }
        finally
        {
            _confirmationOpen = false;
        }

        if (!confirmed)
        {
            FocusSelectedServer();
            return;
        }

        if (viewModel.DeleteServer(row))
        {
            FocusSelectedServer();
        }
    }

    private void FocusServer(ServerRowViewModel row)
    {
        ServersList.SelectedItem = row;
        Dispatcher.UIThread.Post(
            () =>
            {
                ServersList.ScrollIntoView(row);
                ServersList.UpdateLayout();
                ServersList.Focus();
            },
            DispatcherPriority.Loaded);
    }

    private void FocusSelectedServer()
    {
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_viewModel?.SelectedServer is { } row)
                {
                    ServersList.ScrollIntoView(row);
                }

                ServersList.Focus();
            },
            DispatcherPriority.Background);
    }

    private void FocusServerEditor(ServerRowViewModel row)
    {
        ServersList.SelectedItem = row;
        Dispatcher.UIThread.Post(
            () =>
            {
                ServersList.ScrollIntoView(row);
                ServersList.UpdateLayout();

                var container = ServersList.ContainerFromItem(row) as Visual;
                var editor = FindVisibleTextBox(container);

                if (editor is not null)
                {
                    editor.Focus();
                    editor.SelectAll();
                }
            },
            DispatcherPriority.Background);
    }

    private static TextBox? FindVisibleTextBox(Visual? visual)
    {
        if (visual is null)
        {
            return null;
        }

        if (visual is TextBox textBox && textBox.IsVisible)
        {
            return textBox;
        }

        return visual.GetVisualChildren()
            .Select(FindVisibleTextBox)
            .FirstOrDefault(textBox => textBox is not null);
    }
}
