using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MathDesk.Desktop.Views;

public sealed class TokenPressedEventArgs(string token) : EventArgs
{
    public string Token { get; } = token;
}

public partial class ExpressionKeyboard : UserControl
{
    public event EventHandler<TokenPressedEventArgs>? TokenPressed;

    public ExpressionKeyboard() => InitializeComponent();

    private void OnTokenClick(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string token })
            TokenPressed?.Invoke(this, new TokenPressedEventArgs(token));
    }
}
