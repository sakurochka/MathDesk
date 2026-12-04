using Avalonia.Controls;
using Avalonia.Interactivity;
using MathDesk.Desktop.ViewModels;
using MathDesk.Desktop.Views;

namespace MathDesk.Desktop;

public partial class MainWindow : Window
{
    private TextBox? _activeExpressionBox;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void OnExpressionGotFocus(object? sender, RoutedEventArgs args)
    {
        if (sender is TextBox textBox) _activeExpressionBox = textBox;
    }

    private void OnTokenPressed(object? sender, TokenPressedEventArgs args)
    {
        if (_activeExpressionBox is not { } textBox) return;
        var current = textBox.Text ?? string.Empty;
        var start = Math.Clamp(textBox.SelectionStart, 0, current.Length);
        var end = Math.Clamp(textBox.SelectionEnd, start, current.Length);
        textBox.Text = current[..start] + args.Token + current[end..];
        textBox.CaretIndex = start + args.Token.Length;
        textBox.Focus();
    }
}
