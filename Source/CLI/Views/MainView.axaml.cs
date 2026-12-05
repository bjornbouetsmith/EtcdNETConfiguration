using System;
using Avalonia.Controls;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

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
    /// <param name="environment">The selected environment.</param>
    public void Connect(Environment environment)
    {
        _viewModel.Connect(environment);
    }
}
