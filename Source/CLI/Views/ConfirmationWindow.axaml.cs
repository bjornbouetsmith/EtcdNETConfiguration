using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Iciclecreek.Avalonia.WindowManager;

namespace ROOT.Etcd.Configuration.CLI.Views;

/// <summary>
/// A small modal confirmation dialog with OK and Cancel buttons.
/// </summary>
public partial class ConfirmationWindow : ManagedWindow
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfirmationWindow"/> class.
    /// </summary>
    public ConfirmationWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Shows a confirmation dialog and waits for the user's answer.
    /// </summary>
    /// <param name="owner">The visual that owns the dialog.</param>
    /// <param name="title">The dialog title.</param>
    /// <param name="message">The confirmation message.</param>
    /// <returns><see langword="true"/> when OK is chosen; otherwise <see langword="false"/>.</returns>
    public static async Task<bool> ShowAsync(Visual owner, string title, string message)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var dialog = new ConfirmationWindow
        {
            Title = title,
        };

        dialog.MessageText.Text = message;
        return await dialog.ShowDialog<bool>(owner);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Avalonia.Threading.Dispatcher.UIThread.Post(
            () => CancelButton.Focus(),
            Avalonia.Threading.DispatcherPriority.Background);
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                Close(false);
                break;
            case Key.Enter:
                e.Handled = true;
                Close(OkButton.IsFocused);
                break;
            case Key.Tab:
            case Key.Left:
            case Key.Right:
                e.Handled = true;
                if (OkButton.IsFocused)
                {
                    CancelButton.Focus();
                }
                else
                {
                    OkButton.Focus();
                }

                break;
        }
    }

    private void OkButtonClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void CancelButtonClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
