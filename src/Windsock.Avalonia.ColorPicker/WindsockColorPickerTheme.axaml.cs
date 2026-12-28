using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Windsock;

/// <summary>The ColorPicker controls' styles, for Application.Styles after <see cref="WindsockTheme"/>.</summary>
public sealed class WindsockColorPickerTheme : Styles
{
    public WindsockColorPickerTheme(IServiceProvider? services = null) => AvaloniaXamlLoader.Load(services, this);
}
