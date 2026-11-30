namespace ROOT.Etcd.CLI.ViewModels;

/// <summary>
/// A row that can be displayed as two table cells and edited in place.
/// </summary>
public interface IEditableRow
{
    IReadOnlyList<string> DisplayCells { get; }

    IReadOnlyList<string> EditCells { get; }

    bool IsEditing { get; }

    bool IsNew { get; }

    void BeginEdit();

    void SetEditCell(int index, string value);

    bool TryCommit(out string? errorMessage);

    void CancelEdit();
}
