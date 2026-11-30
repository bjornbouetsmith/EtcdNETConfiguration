namespace ROOT.Etcd.CLI.ViewModels;

public sealed class KeyValueRowViewModel : ObservableObject, IEditableRow
{
    private string _key;
    private string _value;
    private string _editKey;
    private string _editValue;
    private bool _isEditing;

    public KeyValueRowViewModel(string key, string value, bool isNew = false)
    {
        _key = key;
        _value = value;
        _editKey = key;
        _editValue = value;
        IsNew = isNew;
    }

    public string Key
    {
        get => _key;
        private set => SetProperty(ref _key, value);
    }

    public string Value
    {
        get => _value;
        private set => SetProperty(ref _value, value);
    }

    public bool IsNew { get; private set; }

    public bool IsEditing
    {
        get => _isEditing;
        private set => SetProperty(ref _isEditing, value);
    }

    public IReadOnlyList<string> DisplayCells => [Key, Value];

    public IReadOnlyList<string> EditCells => [_editKey, _editValue];

    public void BeginEdit()
    {
        _editKey = Key;
        _editValue = Value;
        IsEditing = true;
        OnPropertyChanged(nameof(EditCells));
    }

    public void SetEditCell(int index, string value)
    {
        switch (index)
        {
            case 0:
                _editKey = value;
                break;
            case 1:
                _editValue = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public bool TryCommit(out string? errorMessage)
    {
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(_editKey))
        {
            errorMessage = "Key cannot be empty.";
            return false;
        }

        Key = _editKey.Trim();
        Value = _editValue;
        IsEditing = false;
        IsNew = false;
        OnPropertyChanged(nameof(DisplayCells));
        OnPropertyChanged(nameof(IsNew));
        return true;
    }

    public void CancelEdit()
    {
        _editKey = Key;
        _editValue = Value;
        IsEditing = false;
        OnPropertyChanged(nameof(EditCells));
    }
}
