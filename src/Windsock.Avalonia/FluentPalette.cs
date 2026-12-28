using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Windsock;

/// <summary>
/// Gives Fluent's base palette the desktop's colours, for every control the theme has no resources or template of its own
/// for. Fluent copies its base colours into brushes once, when they are first used, so replacing the colours is not enough
/// while an app runs: the brushes themselves are recoloured, like the theme's own. The keys are those of
/// Accents/BaseResources.xaml and Accents/FluentControlResources.xaml in Avalonia.Themes.Fluent.
/// </summary>
internal static class FluentPalette
{
    private sealed record Role(string Name, Func<UiPalette, Color> Color, params string[] Brushes);

    public static void Apply(IResourceDictionary resources, FluentTheme fluent, UiPalette palette)
    {
        // Fluent's accent brushes do follow their colour.
        SetColor(resources, "SystemAccentColor", palette.Accent);
        foreach (var shade in new[] { "Dark1", "Dark2", "Dark3", "Light1", "Light2", "Light3" })
            SetColor(resources, "SystemAccentColor" + shade, palette.AccentStrong);

        var variant = palette.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
        foreach (var role in Roles)
        {
            var color = role.Color(palette);
            SetColor(resources, $"System{role.Name}Color", color);
            foreach (var key in role.Brushes)
            {
                // Keys another version of Fluent lacks are skipped.
                if (fluent.TryGetResource(key, variant, out var value) && value is SolidColorBrush brush)
                    brush.Color = color;
            }
        }
    }

    /// <summary>Each change makes the whole app look its resources up again, so only when it is one.</summary>
    private static void SetColor(IResourceDictionary resources, string key, Color color)
    {
        if (!resources.TryGetValue(key, out var old) || old is not Color current || current != color)
            resources[key] = color;
    }

    private static Color Alpha(Color color, byte alpha) => UiPalette.WithAlpha(color, alpha);

    private static readonly Role[] Roles =
    [
        new("AltHigh", p => p.View,
            "SystemControlBackgroundAltHighBrush",
            "SystemControlForegroundAltHighBrush",
            "SystemControlHighlightAltAltHighBrush",
            "SystemControlPageBackgroundAltHighBrush"),
        new("AltMediumHigh", p => Alpha(p.View, 0xCC),
            "SystemControlBackgroundAltMediumHighBrush",
            "SystemControlForegroundAltMediumHighBrush",
            "SystemControlHighlightAltAltMediumHighBrush"),
        new("AltMedium", p => Alpha(p.View, 0x99),
            "SystemControlBackgroundAltMediumBrush",
            "SystemControlFocusVisualSecondaryBrush",
            "SystemControlPageBackgroundAltMediumBrush",
            "SystemControlPageBackgroundMediumAltMediumBrush"),
        new("AltMediumLow", p => Alpha(p.View, 0x66),
            "SystemControlBackgroundAltMediumLowBrush"),
        new("AltLow", p => Alpha(p.View, 0x33)),
        new("BaseHigh", p => p.Text,
            "ButtonBackgroundPointerOver",
            "ExpanderChevronBackgroundPointerOver",
            "RepeatButtonBackgroundPointerOver",
            "SplitButtonBackgroundPointerOver",
            "SystemControlBackgroundBaseHighBrush",
            "SystemControlDisabledBaseHighBrush",
            "SystemControlFocusVisualPrimaryBrush",
            "SystemControlForegroundBaseHighBrush",
            "SystemControlHighlightAltBaseHighBrush",
            "SystemControlHighlightBaseHighBrush",
            "SystemControlHyperlinkBaseHighBrush",
            "SystemControlPageTextBaseHighBrush",
            "ToggleButtonBackgroundPointerOver"),
        new("BaseMediumHigh", p => Alpha(p.Text, 0xCC),
            "SystemControlBackgroundBaseMediumHighBrush",
            "SystemControlForegroundBaseMediumHighBrush",
            "SystemControlHighlightAltBaseMediumHighBrush",
            "SystemControlHighlightBaseMediumHighBrush",
            "SystemControlHyperlinkBaseMediumHighBrush"),
        new("BaseMedium", p => Alpha(p.Text, 0x99),
            "SystemControlBackgroundBaseMediumBrush",
            "SystemControlForegroundBaseMediumBrush",
            "SystemControlHighlightAltBaseMediumBrush",
            "SystemControlHighlightBaseMediumBrush",
            "SystemControlHyperlinkBaseMediumBrush",
            "SystemControlPageBackgroundBaseMediumBrush",
            "SystemControlPageTextBaseMediumBrush"),
        new("BaseMediumLow", p => Alpha(p.Text, 0x66),
            "SystemControlBackgroundBaseMediumLowBrush",
            "SystemControlDisabledBaseMediumLowBrush",
            "SystemControlForegroundBaseMediumLowBrush",
            "SystemControlHighlightAltBaseMediumLowBrush",
            "SystemControlHighlightBaseMediumLowBrush"),
        new("BaseLow", p => Alpha(p.Text, 0x33),
            "SystemControlBackgroundBaseLowBrush",
            "SystemControlDisabledBaseLowBrush",
            "SystemControlForegroundBaseLowBrush",
            "SystemControlHighlightAltBaseLowBrush",
            "SystemControlHighlightBaseLowBrush",
            "SystemControlPageBackgroundBaseLowBrush"),
        new("ChromeAltLow", p => p.Text,
            "SystemControlHighlightChromeAltLowBrush"),
        new("ChromeDisabledHigh", p => p.Separator,
            "SystemControlDisabledChromeDisabledHighBrush"),
        new("ChromeDisabledLow", p => p.DisabledText,
            "SystemControlDisabledChromeDisabledLowBrush",
            "SystemControlForegroundChromeDisabledLowBrush"),
        new("ChromeGray", p => p.SecondaryText,
            "SystemControlForegroundChromeGrayBrush"),
        new("ChromeHigh", p => p.Frame,
            "SystemControlDisabledChromeHighBrush",
            "SystemControlForegroundChromeHighBrush",
            "SystemControlHighlightChromeHighBrush"),
        new("ChromeLow", p => p.Window,
            "SystemControlPageBackgroundChromeLowBrush"),
        new("ChromeMedium", p => p.Header,
            "ScrollBarTrackFill",
            "ScrollBarTrackFillPointerOver",
            "ScrollViewerScrollBarsSeparatorBackground",
            "SystemControlBackgroundChromeMediumBrush",
            "SystemControlForegroundChromeMediumBrush"),
        new("ChromeMediumLow", p => p.View,
            "SystemControlBackgroundChromeMediumLowBrush",
            "SystemControlDisabledChromeMediumLowBrush",
            "SystemControlPageBackgroundChromeMediumLowBrush",
            "SystemControlTransientBackgroundBrush"),
        new("ChromeWhite", p => p.OnAccent,
            "SystemControlBackgroundChromeWhiteBrush",
            "SystemControlBackgroundChromeWhiteRevealBorderBrush",
            "SystemControlForegroundChromeWhiteBrush",
            "SystemControlHighlightAltChromeWhiteBrush",
            "SystemControlHighlightChromeWhiteBrush"),
        new("ListLow", p => Alpha(p.Text, 0x19),
            "SystemControlBackgroundListLowBrush",
            "SystemControlForegroundListLowBrush",
            "SystemControlHighlightListLowBrush",
            "SystemControlPageBackgroundListLowBrush"),
        new("ListMedium", p => Alpha(p.Text, 0x33),
            "SystemControlBackgroundListMediumBrush",
            "SystemControlDisabledListMediumBrush",
            "SystemControlForegroundListMediumBrush",
            "SystemControlHighlightListLowRevealBackgroundBrush",
            "SystemControlHighlightListMediumBrush",
            "SystemControlHighlightListMediumRevealBackgroundBrush"),
        new("ErrorText", p => p.Negative,
            "SystemControlErrorTextForegroundBrush"),
        new("Region", p => p.Window,
            "SystemRegionBrush"),
    ];
}
