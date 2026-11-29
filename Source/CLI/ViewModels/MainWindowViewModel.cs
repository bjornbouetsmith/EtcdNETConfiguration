using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IEtcdStore _store;
    private readonly IAppNavigator _navigator;

    [ObservableProperty]
    private string _logText = "Connected...";

    [ObservableProperty]
    private RootRowViewModel? _selectedRoot;

    [ObservableProperty]
    private KeyValueRowViewModel? _selectedKeyValue;

    [ObservableProperty]
    private bool _isExitConfirmationOpen;

    public MainWindowViewModel(IEtcdStore store, IAppNavigator navigator)
    {
        _store = store;
        _navigator = navigator;

        foreach (var root in store.Roots)
        {
            Roots.Add(new RootRowViewModel(root));
        }

        if (Roots.Count > 0)
        {
            SelectedRoot = Roots[0];
        }
    }

    public ObservableCollection<RootRowViewModel> Roots { get; } = new();

    public ObservableCollection<KeyValueRowViewModel> KeyValues { get; } = new();

    public string ConnectionString { get; set; } = string.Empty;

    public bool IsEditingAnything =>
        Roots.Any(root => root.IsEditing) || KeyValues.Any(keyValue => keyValue.IsEditing);

    public void RequestExitConfirmation()
    {
        if (IsEditingAnything)
        {
            return;
        }

        IsExitConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmExit()
    {
        _navigator.Shutdown();
    }

    [RelayCommand]
    private void CancelExit()
    {
        IsExitConfirmationOpen = false;
    }

    partial void OnSelectedRootChanged(RootRowViewModel? oldValue, RootRowViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.IsSelected = false;
            if (oldValue.IsEditing)
            {
                oldValue.Revert();
            }
        }

        if (newValue is not null)
        {
            newValue.IsSelected = true;
        }

        LoadKeyValues(newValue);
    }

    [RelayCommand]
    private void NewRoot()
    {
        CancelAllEdits();

        var entry = _store.AddRoot("/new-root", 0);
        var row = new RootRowViewModel(entry) { IsNew = true };

        Roots.Insert(0, row);
        SelectedRoot = row;
        row.BeginEdit();
    }

    [RelayCommand]
    private void NewKeyValue()
    {
        if (SelectedRoot is null)
        {
            LogText = "Select a root before adding a key/value.";
            return;
        }

        CancelAllEdits();

        var entry = _store.AddKeyValue(SelectedRoot.Entry, "newkey", string.Empty);
        var row = new KeyValueRowViewModel(entry) { IsNew = true };

        KeyValues.Insert(0, row);
        SelectedKeyValue = row;
        row.BeginEdit();
    }

    public void BeginEditRoot(RootRowViewModel row)
    {
        if (row.IsEditing)
        {
            return;
        }

        CancelOtherEdits(row);
        row.BeginEdit();
    }

    public void BeginEditKeyValue(KeyValueRowViewModel row)
    {
        if (row.IsEditing)
        {
            return;
        }

        CancelOtherEdits(row);
        row.BeginEdit();
    }

    public void SaveRoot(RootRowViewModel row)
    {
        if (!row.IsEditing)
        {
            return;
        }

        if (!row.TrySave(out var error))
        {
            LogText = error ?? "Unable to save root.";
            return;
        }

        LogText = $"Saved {row.Root}";
    }

    public void SaveKeyValue(KeyValueRowViewModel row)
    {
        if (!row.IsEditing)
        {
            return;
        }

        if (!row.TrySave(out var error))
        {
            LogText = error ?? "Unable to save key/value.";
            return;
        }

        LogText = $"Saved {row.Key}";
    }

    public void CancelRoot(RootRowViewModel row)
    {
        if (!row.IsEditing)
        {
            return;
        }

        if (row.IsNew && !row.HasChanges)
        {
            var index = Roots.IndexOf(row);
            Roots.Remove(row);
            _store.RemoveRoot(row.Entry);
            SelectRootAfterRemoval(index);
            return;
        }

        row.Revert();
    }

    public void CancelKeyValue(KeyValueRowViewModel row)
    {
        if (!row.IsEditing)
        {
            return;
        }

        if (row.IsNew && !row.HasChanges)
        {
            var index = KeyValues.IndexOf(row);
            KeyValues.Remove(row);
            if (SelectedRoot is not null)
            {
                _store.RemoveKeyValue(SelectedRoot.Entry, row.Entry);
            }

            SelectKeyValueAfterRemoval(index);
            return;
        }

        row.Revert();
    }

    public void DeleteRoot(RootRowViewModel row)
    {
        if (row.IsEditing)
        {
            return;
        }

        var index = Roots.IndexOf(row);
        if (index < 0)
        {
            return;
        }

        Roots.RemoveAt(index);
        _store.RemoveRoot(row.Entry);
        SelectRootAfterRemoval(index);
        LogText = $"Deleted {row.Root}";
    }

    public void DeleteKeyValue(KeyValueRowViewModel row)
    {
        if (row.IsEditing)
        {
            return;
        }

        var index = KeyValues.IndexOf(row);
        if (index < 0)
        {
            return;
        }

        KeyValues.RemoveAt(index);
        if (SelectedRoot is not null)
        {
            _store.RemoveKeyValue(SelectedRoot.Entry, row.Entry);
        }

        SelectKeyValueAfterRemoval(index);
        LogText = $"Deleted {row.Key}";
    }

    private void LoadKeyValues(RootRowViewModel? root)
    {
        foreach (var keyValue in KeyValues)
        {
            if (keyValue.IsEditing)
            {
                keyValue.Revert();
            }
        }

        KeyValues.Clear();
        SelectedKeyValue = null;

        if (root is null)
        {
            return;
        }

        foreach (var keyValue in root.Entry.KeyValues)
        {
            KeyValues.Add(new KeyValueRowViewModel(keyValue));
        }
    }

    private void SelectRootAfterRemoval(int removedIndex)
    {
        if (Roots.Count == 0)
        {
            SelectedRoot = null;
            return;
        }

        var nextIndex = removedIndex > 0 ? removedIndex - 1 : 0;
        SelectedRoot = Roots[Math.Min(nextIndex, Roots.Count - 1)];
    }

    private void SelectKeyValueAfterRemoval(int removedIndex)
    {
        if (KeyValues.Count == 0)
        {
            SelectedKeyValue = null;
            return;
        }

        var nextIndex = removedIndex > 0 ? removedIndex - 1 : 0;
        SelectedKeyValue = KeyValues[Math.Min(nextIndex, KeyValues.Count - 1)];
    }

    private void CancelOtherEdits(object current)
    {
        foreach (var root in Roots.ToList())
        {
            if (!ReferenceEquals(root, current) && root.IsEditing)
            {
                CancelEdit(root);
            }
        }

        foreach (var keyValue in KeyValues.ToList())
        {
            if (!ReferenceEquals(keyValue, current) && keyValue.IsEditing)
            {
                CancelEdit(keyValue);
            }
        }
    }

    private void CancelAllEdits()
    {
        foreach (var root in Roots.ToList())
        {
            if (root.IsEditing)
            {
                CancelEdit(root);
            }
        }

        foreach (var keyValue in KeyValues.ToList())
        {
            if (keyValue.IsEditing)
            {
                CancelEdit(keyValue);
            }
        }
    }

    private void CancelEdit(RootRowViewModel root)
    {
        if (root.IsNew && !root.HasChanges)
        {
            var index = Roots.IndexOf(root);
            if (index < 0)
            {
                root.Revert();
                return;
            }

            var wasSelected = ReferenceEquals(SelectedRoot, root);
            Roots.RemoveAt(index);
            _store.RemoveRoot(root.Entry);

            if (wasSelected)
            {
                SelectRootAfterRemoval(index);
            }

            return;
        }

        root.Revert();
    }

    private void CancelEdit(KeyValueRowViewModel keyValue)
    {
        if (keyValue.IsNew && !keyValue.HasChanges)
        {
            var index = KeyValues.IndexOf(keyValue);
            if (index < 0)
            {
                keyValue.Revert();
                return;
            }

            var wasSelected = ReferenceEquals(SelectedKeyValue, keyValue);
            KeyValues.RemoveAt(index);
            if (SelectedRoot is not null)
            {
                _store.RemoveKeyValue(SelectedRoot.Entry, keyValue.Entry);
            }

            if (wasSelected)
            {
                SelectKeyValueAfterRemoval(index);
            }

            return;
        }

        keyValue.Revert();
    }
}
