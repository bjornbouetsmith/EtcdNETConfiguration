using ROOT.Etcd.CLI.ViewModels;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace ROOT.Etcd.CLI.Views;

/// <summary>
/// A small two-column, inline-editable table pane. It deliberately keeps only UI state
/// (selection, scroll offset, editor controls); the rows and their validation live in view models.
/// </summary>
public sealed class TablePaneView : View
{
    private const int DataTop = 2;

    private readonly string[] _headers;
    private readonly Func<int> _rowCount;
    private readonly Func<int, IEditableRow> _getRow;
    private readonly Func<int> _getSelectedIndex;
    private readonly Action<int> _selectRow;
    private readonly Func<int, bool> _saveRow;
    private readonly Action<int> _deleteRow;
    private readonly Action<int> _cancelNewRow;
    private readonly double _firstColumnShare;
    private readonly List<InlineTextField> _editors = [];
    private InlineTextField? _pendingFocusEditor;
    private int _editingRow = -1;
    private int _firstVisibleRow;

    public TablePaneView(
        string[] headers,
        Func<int> rowCount,
        Func<int, IEditableRow> getRow,
        Func<int> getSelectedIndex,
        Action<int> selectRow,
        Func<int, bool> saveRow,
        Action<int> deleteRow,
        Action<int> cancelNewRow,
        double firstColumnShare = 0.62)
    {
        _headers = headers;
        _rowCount = rowCount;
        _getRow = getRow;
        _getSelectedIndex = getSelectedIndex;
        _selectRow = selectRow;
        _saveRow = saveRow;
        _deleteRow = deleteRow;
        _cancelNewRow = cancelNewRow;
        _firstColumnShare = Math.Clamp(firstColumnShare, 0.3, 0.85);
        CanFocus = true;
        TabStop = TabBehavior.TabStop;
    }

    public bool IsEditing => _editingRow >= 0;

    public void Refresh() => SetNeedsDraw();

    public void StartEditing(int index)
    {
        int count = _rowCount();

        if (index < 0 || index >= count)
        {
            return;
        }

        if (_editingRow >= 0)
        {
            AbandonEditing();
        }

        SetFocus();
        IEditableRow row = _getRow(index);
        row.BeginEdit();
        _editingRow = index;
        _selectRow(index);
        EnsureSelectionVisible();
        CreateEditors(row, index);
        SetNeedsDraw();
    }

    protected override bool OnKeyDown(Key key)
    {
        if (IsEditing)
        {
            return base.OnKeyDown(key);
        }

        if (key == Key.CursorUp)
        {
            MoveSelection(-1);
            return true;
        }

        if (key == Key.CursorDown)
        {
            MoveSelection(1);
            return true;
        }

        if (key == Key.Enter)
        {
            StartEditing(_getSelectedIndex());
            return true;
        }

        if (key == Key.Delete)
        {
            int selected = _getSelectedIndex();

            if (selected >= 0)
            {
                _deleteRow(selected);
                EnsureSelectionVisible();
                SetNeedsDraw();
            }

            return true;
        }

        if (key == Key.Home)
        {
            SelectIndex(0);
            return true;
        }

        if (key == Key.End)
        {
            SelectIndex(_rowCount() - 1);
            return true;
        }

        if (key == Key.Esc)
        {
            return false;
        }

        return base.OnKeyDown(key);
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        base.OnDrawingContent(context);

        int width = Viewport.Width;
        int height = Viewport.Height;

        if (width <= 0 || height <= 0)
        {
            return true;
        }

        EnsureSelectionVisible();

        (int firstColumnWidth, int secondColumnWidth) = GetColumnWidths(width);
        Attribute normal = GetAttributeForRole(VisualRole.Normal);
        SetAttribute(normal);

        Move(0, 0);
        AddStr(BuildLine(_headers[0], _headers[1], firstColumnWidth, secondColumnWidth));

        if (height > 1)
        {
            Move(0, 1);
            AddStr(new string('-', width));
        }

        int rowCount = _rowCount();
        int selectedIndex = _getSelectedIndex();
        int visibleRows = Math.Max(0, height - DataTop);

        for (int visibleRow = 0; visibleRow < visibleRows; visibleRow++)
        {
            int rowIndex = _firstVisibleRow + visibleRow;

            if (rowIndex >= rowCount)
            {
                break;
            }

            IEditableRow row = _getRow(rowIndex);
            int y = DataTop + visibleRow;

            if (rowIndex == selectedIndex && !row.IsEditing)
            {
                SetAttribute(GetAttributeForRole(VisualRole.Focus));
            }
            else
            {
                SetAttribute(normal);
            }

            Move(0, y);

            if (row.IsEditing)
            {
                AddStr(new string(' ', width));
            }
            else
            {
                IReadOnlyList<string> cells = row.DisplayCells;
                AddStr(BuildLine(cells[0], cells[1], firstColumnWidth, secondColumnWidth));
            }
        }

        SetAttribute(normal);
        EnforcePendingEditorFocus();
        return true;
    }

    private void SelectIndex(int index)
    {
        int count = _rowCount();

        if (count == 0)
        {
            _selectRow(-1);
            SetNeedsDraw();
            return;
        }

        _selectRow(Math.Clamp(index, 0, count - 1));
        EnsureSelectionVisible();
        SetNeedsDraw();
    }

    private void MoveSelection(int delta)
    {
        int count = _rowCount();

        if (count == 0)
        {
            _selectRow(-1);
            SetNeedsDraw();
            return;
        }

        int selected = _getSelectedIndex();
        int next = selected < 0 ? 0 : Math.Clamp(selected + delta, 0, count - 1);
        _selectRow(next);
        EnsureSelectionVisible();
        SetNeedsDraw();
    }

    private void EnsureSelectionVisible()
    {
        int count = _rowCount();
        int visibleRows = Math.Max(0, Viewport.Height - DataTop);
        int selected = _getSelectedIndex();

        if (count == 0 || visibleRows == 0)
        {
            _firstVisibleRow = 0;
            return;
        }

        if (selected >= 0)
        {
            if (selected < _firstVisibleRow)
            {
                _firstVisibleRow = selected;
            }
            else if (selected >= _firstVisibleRow + visibleRows)
            {
                _firstVisibleRow = selected - visibleRows + 1;
            }
        }

        _firstVisibleRow = Math.Clamp(_firstVisibleRow, 0, Math.Max(0, count - visibleRows));
    }

    private (int First, int Second) GetColumnWidths(int width)
    {
        if (width <= 3)
        {
            return (Math.Max(1, width / 2), Math.Max(1, width - (width / 2) - 1));
        }

        int first = Math.Max(4, (int)(width * _firstColumnShare));

        if (first >= width)
        {
            first = width / 2;
        }

        int second = Math.Max(1, width - first - 1);
        return (first, second);
    }

    private static string BuildLine(string first, string second, int firstWidth, int secondWidth)
    {
        return string.Concat(Fit(first, firstWidth), "|", Fit(second, secondWidth));
    }

    private static string Fit(string value, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        if (value.Length > width)
        {
            return value[..width];
        }

        return value.PadRight(width);
    }

    private void CreateEditors(IEditableRow row, int index)
    {
        (int firstColumnWidth, int secondColumnWidth) = GetColumnWidths(Viewport.Width);
        int y = DataTop + (index - _firstVisibleRow);

        if (y < DataTop || y >= Viewport.Height)
        {
            _firstVisibleRow = Math.Max(0, index);
            y = DataTop + (index - _firstVisibleRow);
        }

        IReadOnlyList<string> cells = row.EditCells;

        AddEditor(0, cells[0], 0, firstColumnWidth, y);
        AddEditor(1, cells[1], firstColumnWidth + 1, secondColumnWidth, y);

        if (_editors.Count > 0)
        {
            _pendingFocusEditor = _editors[0];
            SetNeedsDraw();
        }
    }

    private void EnforcePendingEditorFocus()
    {
        if (_pendingFocusEditor is not { } editor || !_editors.Contains(editor))
        {
            return;
        }

        if (editor.HasFocus || editor.SetFocus())
        {
            _pendingFocusEditor = null;
            SetNeedsDraw();
        }
    }

    private void AddEditor(int cellIndex, string value, int x, int width, int y)
    {
        InlineTextField editor = new()
        {
            Value = value,
            X = Pos.Absolute(x),
            Y = Pos.Absolute(y),
            Width = Dim.Absolute(Math.Max(1, width)),
            Height = Dim.Absolute(1),
            CanFocus = true
        };

        editor.SaveRequested += OnEditorSave;
        editor.CancelRequested += OnEditorCancel;
        editor.FieldMoveRequested += OnEditorMove;
        editor.Data = cellIndex;
        Add(editor);
        _editors.Add(editor);
    }

    private void OnEditorSave(object? sender, EventArgs e)
    {
        if (_editingRow < 0 || _editors.Count == 0)
        {
            return;
        }

        IEditableRow row = _getRow(_editingRow);

        for (int i = 0; i < _editors.Count; i++)
        {
            row.SetEditCell(i, _editors[i].Value ?? string.Empty);
        }

        if (_saveRow(_editingRow))
        {
            RemoveEditors();
            SetFocus();
        }

        SetNeedsDraw();
    }

    private void OnEditorCancel(object? sender, EventArgs e)
    {
        if (_editingRow < 0)
        {
            return;
        }

        int index = _editingRow;
        IEditableRow row = _getRow(index);

        if (row.IsNew)
        {
            _cancelNewRow(index);
        }
        else
        {
            row.CancelEdit();
        }

        RemoveEditors();
        SetFocus();
        SetNeedsDraw();
    }

    private void OnEditorMove(object? sender, FieldMoveEventArgs e)
    {
        if (sender is not InlineTextField editor)
        {
            return;
        }

        int index = _editors.IndexOf(editor);

        if (index < 0)
        {
            return;
        }

        int next = Math.Clamp(index + (e.MoveNext ? 1 : -1), 0, _editors.Count - 1);
        _editors[next].SetFocus();
    }

    private void AbandonEditing()
    {
        if (_editingRow < 0)
        {
            return;
        }

        IEditableRow row = _getRow(_editingRow);

        if (row.IsNew)
        {
            _cancelNewRow(_editingRow);
        }
        else
        {
            row.CancelEdit();
        }

        RemoveEditors();
    }

    private void RemoveEditors()
    {
        foreach (InlineTextField editor in _editors)
        {
            editor.SaveRequested -= OnEditorSave;
            editor.CancelRequested -= OnEditorCancel;
            editor.FieldMoveRequested -= OnEditorMove;
            Remove(editor);
            editor.Dispose();
        }

        _editors.Clear();
        _pendingFocusEditor = null;
        _editingRow = -1;
    }
}
