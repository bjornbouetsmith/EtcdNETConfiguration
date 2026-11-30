using ROOT.Etcd.CLI.ViewModels;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace ROOT.Etcd.CLI.Views;

public sealed class MainWindowView : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly TablePaneView _rootsPane;
    private readonly TablePaneView _keyValuesPane;
    private readonly Label _logLabel;

    public MainWindowView(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        Title = "etcd Key/Value Manager";
        Width = Dim.Fill();
        Height = Dim.Fill();

        FrameView rootsFrame = new()
        {
            Title = "Roots",
            X = 0,
            Y = 0,
            Width = Dim.Percent(42),
            Height = Dim.Fill(Dim.Absolute(4))
        };

        FrameView keyValuesFrame = new()
        {
            Title = "Key and values",
            X = Pos.Right(rootsFrame),
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(Dim.Absolute(4))
        };

        _rootsPane = new TablePaneView(
            ["Root", "Priority"],
            () => viewModel.Roots.Count,
            index => viewModel.Roots[index],
            () => viewModel.SelectedRootIndex,
            viewModel.SelectRootIndex,
            viewModel.TrySaveRoot,
            viewModel.DeleteRoot,
            viewModel.CancelNewRoot,
            0.7);

        _keyValuesPane = new TablePaneView(
            ["Key", "Value"],
            () => viewModel.KeyValues.Count,
            index => viewModel.KeyValues[index],
            () => viewModel.SelectedKeyValueIndex,
            viewModel.SelectKeyValueIndex,
            viewModel.TrySaveKeyValue,
            viewModel.DeleteKeyValue,
            viewModel.CancelNewKeyValue,
            0.58);

        _rootsPane.X = 0;
        _rootsPane.Y = 0;
        _rootsPane.Width = Dim.Fill();
        _rootsPane.Height = Dim.Fill(Dim.Absolute(2));

        _keyValuesPane.X = 0;
        _keyValuesPane.Y = 0;
        _keyValuesPane.Width = Dim.Fill();
        _keyValuesPane.Height = Dim.Fill(Dim.Absolute(2));

        Button newRootButton = new()
        {
            Title = "New",
            X = 1,
            Y = Pos.AnchorEnd(1),
            Width = Dim.Absolute(10),
            TabStop = TabBehavior.NoStop
        };

        newRootButton.HotKey = Key.N.WithAlt;
        newRootButton.Accepted += (_, _) => CreateRoot();

        Button newKeyValueButton = new()
        {
            Title = "New",
            X = 1,
            Y = Pos.AnchorEnd(1),
            Width = Dim.Absolute(10),
            TabStop = TabBehavior.NoStop
        };

        newKeyValueButton.HotKey = Key.K.WithAlt;
        newKeyValueButton.Accepted += (_, _) => CreateKeyValue();

        rootsFrame.Add(_rootsPane, newRootButton);
        keyValuesFrame.Add(_keyValuesPane, newKeyValueButton);

        FrameView logFrame = new()
        {
            Title = "Log",
            X = 0,
            Y = Pos.Bottom(rootsFrame),
            Width = Dim.Fill(),
            Height = Dim.Absolute(4)
        };

        _logLabel = new Label
        {
            Text = viewModel.LogMessage,
            X = 1,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Absolute(1)
        };

        logFrame.Add(_logLabel);
        Add(rootsFrame, keyValuesFrame, logFrame);

        _viewModel.PropertyChanged += (_, _) => RefreshPanes();
        _viewModel.Roots.CollectionChanged += (_, _) => RefreshPanes();
        _viewModel.KeyValues.CollectionChanged += (_, _) => RefreshPanes();

        Initialized += (_, _) => _rootsPane.SetFocus();
    }

    protected override bool OnKeyDown(Key key)
    {
        // The panes live inside non-focusable FrameViews, so Terminal.Gui's built-in focus
        // navigation cannot move between them. Cycle explicitly instead.
        if (key == Key.Tab || key == Key.Tab.WithShift)
        {
            if (_rootsPane.HasFocus)
            {
                _keyValuesPane.SetFocus();
            }
            else
            {
                _rootsPane.SetFocus();
            }

            SetNeedsDraw();
            return true;
        }

        if (key == Key.Esc && !_rootsPane.IsEditing && !_keyValuesPane.IsEditing)
        {
            ShowExitConfirmation();
            return true;
        }

        return base.OnKeyDown(key);
    }

    private void CreateRoot()
    {
        _viewModel.NewRootCommand.Execute(null);
        _rootsPane.SetFocus();
        _rootsPane.StartEditing(_viewModel.SelectedRootIndex);
        RefreshPanes();
    }

    private void CreateKeyValue()
    {
        _viewModel.NewKeyValueCommand.Execute(null);
        _keyValuesPane.SetFocus();
        _keyValuesPane.StartEditing(_viewModel.SelectedKeyValueIndex);
        RefreshPanes();
    }

    private void RefreshPanes()
    {
        _logLabel.Text = _viewModel.LogMessage;
        _rootsPane.Refresh();
        _keyValuesPane.Refresh();
    }

    private void ShowExitConfirmation()
    {
        IApplication? app = App;

        if (app is null)
        {
            return;
        }

        using Dialog dialog = new()
        {
            Title = "Exit",
            Width = Dim.Percent(40),
            Height = Dim.Absolute(8)
        };

        dialog.Add(new Label
        {
            Text = "Exit application?",
            X = Pos.Center(),
            Y = 1
        });

        Button okButton = new() { Title = "OK" };
        dialog.AddButton(okButton);
        dialog.AddButton(new Button { Title = "Cancel" });
        dialog.ButtonAlignment = Alignment.Center;
        dialog.Initialized += (_, _) => okButton.SetFocus();

        app.Run(dialog);

        if (dialog.Result == 0)
        {
            app.RequestStop();
        }
    }
}
