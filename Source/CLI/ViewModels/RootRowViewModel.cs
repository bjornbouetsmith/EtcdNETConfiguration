using System.Globalization;

namespace ROOT.Etcd.CLI.ViewModels;

public sealed class RootRowViewModel : ObservableObject, IEditableRow
{
    private string _root;
    private int _priority;
    private string _editRoot;
    private string _editPriority;
    private bool _isEditing;

    public RootRowViewModel(string root, int priority, bool isNew = false)
    {
        _root = root;
        _priority = priority;
        _editRoot = root;
        _editPriority = priority.ToString(CultureInfo.InvariantCulture);
        IsNew = isNew;
    }

    public string Root
    {
        get => _root;
        private set => SetProperty(ref _root, value);
    }

    public int Priority
    {
        get => _priority;
        private set => SetProperty(ref _priority, value);
    }

    public bool IsNew { get; private set; }

    public bool IsEditing
    {
        get => _isEditing;
        private set => SetProperty(ref _isEditing, value);
    }

    public IReadOnlyList<string> DisplayCells =>
        [Root, Priority.ToString(CultureInfo.InvariantCulture)];

    public IReadOnlyList<string> EditCells => [_editRoot, _editPriority];

    public void BeginEdit()
    {
        _editRoot = Root;
        _editPriority = Priority.ToString(CultureInfo.InvariantCulture);
        IsEditing = true;
        OnPropertyChanged(nameof(EditCells));
    }

    public void SetEditCell(int index, string value)
    {
        switch (index)
        {
            case 0:
                _editRoot = value;
                break;
            case 1:
                _editPriority = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public bool TryCommit(out string? errorMessage)
    {
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(_editRoot))
        {
            errorMessage = "Root cannot be empty.";
            return false;
        }

        if (!int.TryParse(_editPriority, NumberStyles.Integer, CultureInfo.InvariantCulture, out int priority))
        {
            errorMessage = "Priority must be an integer.";
            return false;
        }

        Root = _editRoot.Trim();
        Priority = priority;
        IsEditing = false;
        IsNew = false;
        OnPropertyChanged(nameof(DisplayCells));
        OnPropertyChanged(nameof(IsNew));
        return true;
    }

    public void CancelEdit()
    {
        _editRoot = Root;
        _editPriority = Priority.ToString(CultureInfo.InvariantCulture);
        IsEditing = false;
        OnPropertyChanged(nameof(EditCells));
    }
}
