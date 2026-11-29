using System;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Services;

public sealed class MainViewModelFactory : IMainViewModelFactory
{
    private readonly IServiceProvider _services;

    public MainViewModelFactory(IServiceProvider services)
    {
        _services = services;
    }

    public MainWindowViewModel Create(string connectionString)
    {
        var viewModel = _services.GetRequiredService<MainWindowViewModel>();
        viewModel.ConnectionString = connectionString;
        return viewModel;
    }
}
