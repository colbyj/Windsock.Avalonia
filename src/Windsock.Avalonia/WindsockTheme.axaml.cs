using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Windsock;

/// <summary>The whole theme, for Application.Styles. It includes FluentTheme. Then call <see cref="ThemeManager.Start"/>.</summary>
public sealed class WindsockTheme : Styles
{
    public WindsockTheme(IServiceProvider? services = null) => AvaloniaXamlLoader.Load(services, this);

    internal FluentTheme Fluent => this.OfType<FluentTheme>().Single();
}
