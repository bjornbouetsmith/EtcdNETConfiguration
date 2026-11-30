using System.Collections.ObjectModel;
using ROOT.Etcd.CLI.Services;

namespace ROOT.Etcd.CLI.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IEtcdStore _store;
    private RootRowViewModel? _selectedRoot;
    private KeyValueRowViewModel? _selectedKeyValue;
    private string _logMessage = "Connected...";

    public MainWindowViewModel(IEtcdStore store)
    {
        _store = store;
        NewRootCommand = new RelayCommand(NewRoot);
        NewKeyValueCommand = new RelayCommand(NewKeyValue);
    }

    public ObservableCollection<RootRowViewModel> Roots { get; } = [];

    public ObservableCollection<KeyValueRowViewModel> KeyValues { get; } = [];

    public RelayCommand NewRootCommand { get; }

    public RelayCommand NewKeyValueCommand { get; }

    public RootRowViewModel? SelectedRoot
    {
        get => _selectedRoot;
        private set
        {
            if (SetProperty(ref _selectedRoot, value))
            {
                OnPropertyChanged(nameof(SelectedRootIndex));
            }
        }
    }

    public KeyValueRowViewModel? SelectedKeyValue
    {
        get => _selectedKeyValue;
        private set
        {
            if (SetProperty(ref _selectedKeyValue, value))
            {
                OnPropertyChanged(nameof(SelectedKeyValueIndex));
            }
        }
    }

    public int SelectedRootIndex => _selectedRoot is null ? -1 : Roots.IndexOf(_selectedRoot);

    public int SelectedKeyValueIndex => _selectedKeyValue is null ? -1 : KeyValues.IndexOf(_selectedKeyValue);

    public string LogMessage
    {
        get => _logMessage;
        private set => SetProperty(ref _logMessage, value);
    }

    public void Initialize()
    {
        foreach (EtcdRoot root in _store.GetRoots())
        {
            Roots.Add(new RootRowViewModel(root.Root, root.Priority));
        }

        SelectRootIndex(Roots.Count > 0 ? 0 : -1);
    }

    public void SelectRootIndex(int index)
    {
        if (index < 0 || index >= Roots.Count)
        {
            SelectedRoot = null;
            KeyValues.Clear();
            SelectedKeyValue = null;
            return;
        }

        SelectedRoot = Roots[index];
        LoadKeyValues();
    }

    public void SelectKeyValueIndex(int index)
    {
        SelectedKeyValue = index >= 0 && index < KeyValues.Count ? KeyValues[index] : null;
    }

    public void NewRoot()
    {
        RootRowViewModel row = new("/new-root", 0, isNew: true);
        Roots.Insert(0, row);
        SelectRootIndex(0);
        row.BeginEdit();
    }

    public void NewKeyValue()
    {
        if (_selectedRoot is null)
        {
            SetLog("Select a root before adding a key/value.");
            return;
        }

        KeyValueRowViewModel row = new($"{_selectedRoot.Root}/newkey", string.Empty, isNew: true);
        KeyValues.Insert(0, row);
        SelectKeyValueIndex(0);
        row.BeginEdit();
    }

    public bool TrySaveRoot(int index)
    {
        if (index < 0 || index >= Roots.Count)
        {
            return false;
        }

        RootRowViewModel row = Roots[index];
        string originalRoot = row.Root;

        if (!row.TryCommit(out string? errorMessage))
        {
            SetLog(errorMessage ?? "Invalid root.");
            return false;
        }

        _store.SaveRoot(originalRoot, row.Root, row.Priority);

        if (!string.Equals(originalRoot, row.Root, StringComparison.Ordinal))
        {
            LoadKeyValues();
        }

        SetLog($"Saved {row.Root}");
        OnPropertyChanged(nameof(SelectedRootIndex));
        return true;
    }

    public bool TrySaveKeyValue(int index)
    {
        if (_selectedRoot is null || index < 0 || index >= KeyValues.Count)
        {
            return false;
        }

        KeyValueRowViewModel row = KeyValues[index];
        string originalKey = row.Key;

        if (!row.TryCommit(out string? errorMessage))
        {
            SetLog(errorMessage ?? "Invalid key/value.");
            return false;
        }

        _store.SaveValue(_selectedRoot.Root, originalKey, row.Key, row.Value);
        SetLog($"Saved {row.Key}");
        OnPropertyChanged(nameof(SelectedKeyValueIndex));
        return true;
    }

    public void DeleteRoot(int index)
    {
        if (index < 0 || index >= Roots.Count)
        {
            return;
        }

        RootRowViewModel row = Roots[index];
        _store.DeleteRoot(row.Root);
        Roots.RemoveAt(index);

        SelectRootIndex(Roots.Count == 0 ? -1 : Math.Min(index - 1, Roots.Count - 1));
        SetLog($"Deleted {row.Root}");
    }

    public void DeleteKeyValue(int index)
    {
        if (_selectedRoot is null || index < 0 || index >= KeyValues.Count)
        {
            return;
        }

        KeyValueRowViewModel row = KeyValues[index];
        _store.DeleteValue(_selectedRoot.Root, row.Key);
        KeyValues.RemoveAt(index);

        SelectKeyValueIndex(KeyValues.Count == 0 ? -1 : Math.Min(index - 1, KeyValues.Count - 1));
        SetLog($"Deleted {row.Key}");
    }

    public void CancelNewRoot(int index)
    {
        if (index < 0 || index >= Roots.Count)
        {
            return;
        }

        RootRowViewModel row = Roots[index];

        if (!row.IsNew)
        {
            row.CancelEdit();
            return;
        }

        Roots.RemoveAt(index);
        SelectRootIndex(Roots.Count == 0 ? -1 : Math.Min(index - 1, Roots.Count - 1));
    }

    public void CancelNewKeyValue(int index)
    {
        if (index < 0 || index >= KeyValues.Count)
        {
            return;
        }

        KeyValueRowViewModel row = KeyValues[index];

        if (!row.IsNew)
        {
            row.CancelEdit();
            return;
        }

        KeyValues.RemoveAt(index);
        SelectKeyValueIndex(KeyValues.Count == 0 ? -1 : Math.Min(index - 1, KeyValues.Count - 1));
    }

    public void SetLog(string message)
    {
        LogMessage = message;
    }

    private void LoadKeyValues()
    {
        KeyValues.Clear();
        SelectedKeyValue = null;

        if (_selectedRoot is null)
        {
            return;
        }

        EtcdRoot? root = _store.FindRoot(_selectedRoot.Root);

        if (root is null)
        {
            return;
        }

        foreach (EtcdKeyValue value in root.Values)
        {
            KeyValues.Add(new KeyValueRowViewModel(value.Key, value.Value));
        }
    }
}
