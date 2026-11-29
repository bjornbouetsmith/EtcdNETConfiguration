using System;
using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class KeyValueRowViewModel : ObservableObject
{
    private readonly KeyValueEntry _entry;

    public KeyValueRowViewModel(KeyValueEntry entry)
    {
        _entry = entry;
        _key = entry.Key;
        _value = entry.Value;
        _editKey = entry.Key;
        _editValue = entry.Value;
    }

    [ObservableProperty]
    private string _key;

    [ObservableProperty]
    private string _value;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private string _editKey;

    [ObservableProperty]
    private string _editValue;

    public KeyValueEntry Entry => _entry;

    public bool HasChanges =>
        !string.Equals(EditKey, Key, StringComparison.Ordinal) ||
        !string.Equals(EditValue, Value, StringComparison.Ordinal);

    public void BeginEdit()
    {
        EditKey = Key;
        EditValue = Value;
        IsEditing = true;
    }

    public bool TrySave(out string? error)
    {
        var key = EditKey.Trim();
        if (key.Length == 0)
        {
            error = "Key cannot be empty.";
            return false;
        }

        Key = key;
        Value = EditValue;
        _entry.Key = key;
        _entry.Value = EditValue;
        EditKey = key;
        IsEditing = false;
        IsNew = false;
        error = null;
        return true;
    }

    public void Revert()
    {
        EditKey = Key;
        EditValue = Value;
        IsEditing = false;
        IsNew = false;
    }
}
