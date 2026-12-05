using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Represents one editable server row in the environment editor.
/// </summary>
public sealed partial class ServerRowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _value = string.Empty;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerRowViewModel"/> class.
    /// </summary>
    /// <param name="value">The persisted server URL.</param>
    /// <param name="isNew">Whether the row has not yet been persisted.</param>
    public ServerRowViewModel(string value, bool isNew = false)
    {
        Value = value ?? throw new ArgumentNullException(nameof(value));
        PersistedValue = isNew ? null : value;
        IsNew = isNew;
    }

    /// <summary>
    /// Gets or sets the last persisted value of this row.
    /// </summary>
    public string? PersistedValue { get; set; }

    /// <summary>
    /// Gets a value indicating whether the row displays an error.
    /// </summary>
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>
    /// Gets a value indicating whether the row is not in edit mode.
    /// </summary>
    public bool IsNotEditing => !IsEditing;

    /// <summary>
    /// Gets a value indicating whether the row has no value yet.
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(Value);

    /// <summary>
    /// Gets the text displayed when the row is not being edited.
    /// </summary>
    public string DisplayValue => string.IsNullOrEmpty(Value) ? "(empty)" : Value;

    partial void OnIsEditingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsNotEditing));
    }

    partial void OnErrorMessageChanged(string? value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    partial void OnValueChanged(string value)
    {
        OnPropertyChanged(nameof(DisplayValue));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
