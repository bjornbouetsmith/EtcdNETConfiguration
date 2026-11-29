using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class RootRowViewModel : ObservableObject
{
    private readonly RootEntry _entry;

    public RootRowViewModel(RootEntry entry)
    {
        _entry = entry;
        _root = entry.Root;
        _priority = entry.Priority;
        _editRoot = entry.Root;
        _editPriority = entry.Priority.ToString(CultureInfo.InvariantCulture);
    }

    [ObservableProperty]
    private string _root;

    [ObservableProperty]
    private int _priority;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _editRoot;

    [ObservableProperty]
    private string _editPriority;

    public RootEntry Entry => _entry;

    public bool HasChanges =>
        !string.Equals(EditRoot, Root, StringComparison.Ordinal) ||
        !string.Equals(EditPriority, Priority.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    public void BeginEdit()
    {
        EditRoot = Root;
        EditPriority = Priority.ToString(CultureInfo.InvariantCulture);
        IsEditing = true;
    }

    public bool TrySave(out string? error)
    {
        var root = EditRoot.Trim();
        if (root.Length == 0)
        {
            error = "Root cannot be empty.";
            return false;
        }

        if (!int.TryParse(EditPriority, NumberStyles.Integer, CultureInfo.InvariantCulture, out var priority))
        {
            error = $"Priority '{EditPriority}' is not a valid integer.";
            return false;
        }

        Root = root;
        Priority = priority;
        _entry.Root = root;
        _entry.Priority = priority;
        EditRoot = root;
        EditPriority = priority.ToString(CultureInfo.InvariantCulture);
        IsEditing = false;
        IsNew = false;
        error = null;
        return true;
    }

    public void Revert()
    {
        EditRoot = Root;
        EditPriority = Priority.ToString(CultureInfo.InvariantCulture);
        IsEditing = false;
        IsNew = false;
    }
}
