using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Views;

public partial class MainView : UserControl
{
    private static readonly TimeSpan DoubleClickWindow = TimeSpan.FromMilliseconds(500);

    private MainWindowViewModel? _viewModel;
    private Control? _focusBeforeExitDialog;
    private RootRowViewModel? _lastClickedRoot;
    private DateTime _lastRootClickAt;
    private KeyValueRowViewModel? _lastClickedKeyValue;
    private DateTime _lastKeyValueClickAt;

    public MainView()
    {
        InitializeComponent();

        AddHandler(KeyDownEvent, OnMainKeyDown, RoutingStrategies.Tunnel, true);

        RootsList.AddHandler(KeyDownEvent, OnRootsKeyDown, RoutingStrategies.Bubble, true);
        KeyValuesList.AddHandler(KeyDownEvent, OnKeyValuesKeyDown, RoutingStrategies.Bubble, true);

        // Consolonia does not report click counts, so double-click is detected here.
        RootsList.AddHandler(PointerPressedEvent, OnRootsPointerPressed, RoutingStrategies.Tunnel, true);
        KeyValuesList.AddHandler(PointerPressedEvent, OnKeyValuesPointerPressed, RoutingStrategies.Tunnel, true);

        RootsList.DoubleTapped += OnRootsDoubleTapped;
        KeyValuesList.DoubleTapped += OnKeyValuesDoubleTapped;

        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        Dispatcher.UIThread.Post(() => RootsList.Focus(), DispatcherPriority.Background);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Unsubscribe();
        _viewModel = DataContext as MainWindowViewModel;

        if (_viewModel is null)
        {
            return;
        }

        Subscribe();
        Dispatcher.UIThread.Post(() => RootsList.Focus(), DispatcherPriority.Background);
    }

    private void OnMainKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel is null || e.Key != Key.Escape)
        {
            return;
        }

        if (_viewModel.IsExitConfirmationOpen)
        {
            _viewModel.CancelExitCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (_viewModel.IsEditingAnything)
        {
            // Let the row-level handler revert the active edit.
            return;
        }

        _viewModel.RequestExitConfirmation();
        e.Handled = true;
    }

    private void OnMainViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is null || e.PropertyName != nameof(MainWindowViewModel.IsExitConfirmationOpen))
        {
            return;
        }

        if (_viewModel.IsExitConfirmationOpen)
        {
            _focusBeforeExitDialog = KeyValuesList.IsKeyboardFocusWithin ? KeyValuesList : RootsList;
            Dispatcher.UIThread.Post(() => CancelExitButton.Focus(), DispatcherPriority.Background);
        }
        else
        {
            var target = _focusBeforeExitDialog ?? RootsList;
            _focusBeforeExitDialog = null;
            Dispatcher.UIThread.Post(() => target.Focus(), DispatcherPriority.Background);
        }
    }

    private void Subscribe()
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Roots.CollectionChanged += OnRootsCollectionChanged;
        _viewModel.KeyValues.CollectionChanged += OnKeyValuesCollectionChanged;
        _viewModel.PropertyChanged += OnMainViewModelPropertyChanged;

        foreach (var root in _viewModel.Roots)
        {
            root.PropertyChanged += OnRootPropertyChanged;
        }

        foreach (var keyValue in _viewModel.KeyValues)
        {
            keyValue.PropertyChanged += OnKeyValuePropertyChanged;
        }
    }

    private void Unsubscribe()
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Roots.CollectionChanged -= OnRootsCollectionChanged;
        _viewModel.KeyValues.CollectionChanged -= OnKeyValuesCollectionChanged;
        _viewModel.PropertyChanged -= OnMainViewModelPropertyChanged;

        foreach (var root in _viewModel.Roots)
        {
            root.PropertyChanged -= OnRootPropertyChanged;
        }

        foreach (var keyValue in _viewModel.KeyValues)
        {
            keyValue.PropertyChanged -= OnKeyValuePropertyChanged;
        }
    }

    private void OnRootsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (var item in e.OldItems.OfType<RootRowViewModel>())
            {
                item.PropertyChanged -= OnRootPropertyChanged;
            }
        }

        if (e.NewItems is null)
        {
            return;
        }

        foreach (var item in e.NewItems.OfType<RootRowViewModel>())
        {
            item.PropertyChanged += OnRootPropertyChanged;
        }
    }

    private void OnKeyValuesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (var item in e.OldItems.OfType<KeyValueRowViewModel>())
            {
                item.PropertyChanged -= OnKeyValuePropertyChanged;
            }
        }

        if (e.NewItems is null)
        {
            return;
        }

        foreach (var item in e.NewItems.OfType<KeyValueRowViewModel>())
        {
            item.PropertyChanged += OnKeyValuePropertyChanged;
        }
    }

    private void OnRootsPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_viewModel is null || !e.GetCurrentPoint(RootsList).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var row = (e.Source as Control)?.DataContext as RootRowViewModel;
        if (row is null || row.IsEditing)
        {
            _lastClickedRoot = null;
            return;
        }

        var now = DateTime.UtcNow;
        if (ReferenceEquals(row, _lastClickedRoot) && now - _lastRootClickAt <= DoubleClickWindow)
        {
            _lastClickedRoot = null;
            _viewModel.SelectedRoot = row;
            _viewModel.BeginEditRoot(row);
            e.Handled = true;
            return;
        }

        _lastClickedRoot = row;
        _lastRootClickAt = now;
    }

    private void OnKeyValuesPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_viewModel is null || !e.GetCurrentPoint(KeyValuesList).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var row = (e.Source as Control)?.DataContext as KeyValueRowViewModel;
        if (row is null || row.IsEditing)
        {
            _lastClickedKeyValue = null;
            return;
        }

        var now = DateTime.UtcNow;
        if (ReferenceEquals(row, _lastClickedKeyValue) && now - _lastKeyValueClickAt <= DoubleClickWindow)
        {
            _lastClickedKeyValue = null;
            _viewModel.SelectedKeyValue = row;
            _viewModel.BeginEditKeyValue(row);
            e.Handled = true;
            return;
        }

        _lastClickedKeyValue = row;
        _lastKeyValueClickAt = now;
    }

    private void OnRootPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RootRowViewModel.IsEditing))
        {
            return;
        }

        if (sender is RootRowViewModel { IsEditing: true })
        {
            FocusFirstEditor(RootsList);
        }
        else
        {
            FocusList(RootsList);
        }
    }

    private void OnKeyValuePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(KeyValueRowViewModel.IsEditing))
        {
            return;
        }

        if (sender is KeyValueRowViewModel { IsEditing: true })
        {
            FocusFirstEditor(KeyValuesList);
        }
        else
        {
            FocusList(KeyValuesList);
        }
    }

    private static void FocusList(ListBox listBox)
    {
        Dispatcher.UIThread.Post(() => listBox.Focus(), DispatcherPriority.Background);
    }

    private static void FocusFirstEditor(ListBox listBox)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var editor = listBox.GetVisualDescendants()
                .OfType<TextBox>()
                .FirstOrDefault(textBox => textBox.IsVisible);

            if (editor is null)
            {
                return;
            }

            editor.Focus();
            editor.SelectAll();
        }, DispatcherPriority.ApplicationIdle);
    }

    private void OnRootsKeyDown(object? sender, KeyEventArgs e)
    {
        var row = _viewModel?.SelectedRoot;
        if (row is null)
        {
            return;
        }

        if (row.IsEditing)
        {
            if (e.Key == Key.Enter)
            {
                _viewModel!.SaveRoot(row);
                if (!row.IsEditing)
                {
                    FocusList(RootsList);
                }

                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _viewModel!.CancelRoot(row);
                FocusList(RootsList);
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.Enter)
        {
            _viewModel!.BeginEditRoot(row);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            _viewModel!.DeleteRoot(row);
            FocusList(RootsList);
            e.Handled = true;
        }
    }

    private void OnKeyValuesKeyDown(object? sender, KeyEventArgs e)
    {
        var row = _viewModel?.SelectedKeyValue;
        if (row is null)
        {
            return;
        }

        if (row.IsEditing)
        {
            if (e.Key == Key.Enter)
            {
                _viewModel!.SaveKeyValue(row);
                if (!row.IsEditing)
                {
                    FocusList(KeyValuesList);
                }

                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _viewModel!.CancelKeyValue(row);
                FocusList(KeyValuesList);
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.Enter)
        {
            _viewModel!.BeginEditKeyValue(row);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            _viewModel!.DeleteKeyValue(row);
            FocusList(KeyValuesList);
            e.Handled = true;
        }
    }

    private void OnRootsDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        var row = (e.Source as Control)?.DataContext as RootRowViewModel ?? _viewModel.SelectedRoot;
        if (row is { IsEditing: false })
        {
            _viewModel.SelectedRoot = row;
            _viewModel.BeginEditRoot(row);
            e.Handled = true;
        }
    }

    private void OnKeyValuesDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        var row = (e.Source as Control)?.DataContext as KeyValueRowViewModel ?? _viewModel.SelectedKeyValue;
        if (row is { IsEditing: false })
        {
            _viewModel.SelectedKeyValue = row;
            _viewModel.BeginEditKeyValue(row);
            e.Handled = true;
        }
    }
}
