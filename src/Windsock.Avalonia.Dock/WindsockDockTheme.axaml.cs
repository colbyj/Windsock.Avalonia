using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Windsock;

/// <summary>The style of <see cref="PaneDock"/>, for Application.Styles after <see cref="WindsockTheme"/>.</summary>
public sealed class WindsockDockTheme : Styles
{
    public WindsockDockTheme(IServiceProvider? services = null) => AvaloniaXamlLoader.Load(services, this);
}
