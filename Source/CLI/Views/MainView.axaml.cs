using System;
using Avalonia.Controls;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Views;

/// <summary>
/// The main application view shown after an environment is selected.
/// </summary>
public partial class MainView : UserControl
{
    private readonly MainWindowViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainView"/> class.
    /// </summary>
    /// <param name="viewModel">The main view model.</param>
    public MainView(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        DataContext = _viewModel;
    }

    /// <summary>
    /// Connects the main view to the selected environment.
    /// </summary>
    /// <param name="etcdEnvironment">The selected environment.</param>
    public void Connect(EtcdEnvironment etcdEnvironment)
    {
        _viewModel.Connect(etcdEnvironment);
    }
}
