using ROOT.Etcd.CLI.ViewModels;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace ROOT.Etcd.CLI.Views;

public sealed class ConnectDialog : Dialog
{
    public ConnectDialog(ConnectViewModel viewModel)
    {
        Title = "Connect to etcd";
        Width = Dim.Percent(70);
        Height = Dim.Absolute(9);

        TextField connectionString = new()
        {
            X = Pos.Center(),
            Y = 2,
            Width = Dim.Percent(90),
            Height = Dim.Absolute(1),
            Value = viewModel.ConnectionString
        };

        Button connectButton = new()
        {
            Title = "Connect",
            IsDefault = true
        };

        Button cancelButton = new()
        {
            Title = "Cancel"
        };

        connectButton.Accepted += (_, _) =>
        {
            viewModel.ConnectionString = connectionString.Value ?? string.Empty;
        };

        Add(connectionString);
        AddButton(connectButton);
        AddButton(cancelButton);
        ButtonAlignment = Alignment.Center;
        DefaultAcceptView = connectButton;
        connectButton.IsDefault = true;
        cancelButton.IsDefault = false;
        Initialized += (_, _) => connectionString.SetFocus();
    }
}
