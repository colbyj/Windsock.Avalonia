using Avalonia.Media;

namespace Windsock.Tests;

/// <summary>What is drawn on what, in every look: words at a contrast of 4.5, marks and focus frames at 3 (WCAG).</summary>
public class ContrastTests
{
    private const double Words = 4.5, Marks = 3;

    private static readonly Dictionary<string, UiPalette> Looks = new()
    {
        ["Windows light"] = UiPalette.Windows11(false, Color.Parse("#0067C0")),
        ["Windows dark"] = UiPalette.Windows11(true, Color.Parse("#4CC2FF")),
        ["Breeze light"] = UiPalette.Breeze(false),
        ["Breeze dark"] = UiPalette.Breeze(true),
        ["GTK light"] = UiPalette.Adwaita(false),
        ["GTK dark"] = UiPalette.Adwaita(true),
    };

    private static readonly (string[] Drawn, string[] On, double Least)[] Pairs =
    [
        ([nameof(UiPalette.Text)],
            [nameof(UiPalette.Window), nameof(UiPalette.Header), nameof(UiPalette.HeaderInactive), nameof(UiPalette.View), nameof(UiPalette.RowAlternate),
                nameof(UiPalette.Button), nameof(UiPalette.ButtonOn), nameof(UiPalette.ToolTip), nameof(UiPalette.TabInactive), nameof(UiPalette.TabHover),
                nameof(UiPalette.MenuHighlight), nameof(UiPalette.AccentTint), nameof(UiPalette.AccentPressed),
                nameof(UiPalette.NeutralTint), nameof(UiPalette.NegativeTint), nameof(UiPalette.PositiveTint)], Words),
        ([nameof(UiPalette.SecondaryText)], [nameof(UiPalette.Window), nameof(UiPalette.View), nameof(UiPalette.RowAlternate), nameof(UiPalette.Header)], Words),
        ([nameof(UiPalette.Link), nameof(UiPalette.AccentText), nameof(UiPalette.PositiveText), nameof(UiPalette.NeutralText), nameof(UiPalette.NegativeText)],
            [nameof(UiPalette.Window), nameof(UiPalette.View), nameof(UiPalette.Button)], Words),
        // The state of a row or a tab, and the cross of one under the pointer.
        ([nameof(UiPalette.AccentText), nameof(UiPalette.PositiveText), nameof(UiPalette.NeutralText), nameof(UiPalette.NegativeText)],
            [nameof(UiPalette.AccentTint), nameof(UiPalette.AccentPressed), nameof(UiPalette.TabInactive), nameof(UiPalette.TabHover)], Marks),
        ([nameof(UiPalette.Text)], [nameof(UiPalette.AccentHover)], Marks),
        ([nameof(UiPalette.OnSelection)], [nameof(UiPalette.Selection)], Words),
        ([nameof(UiPalette.OnNegative)], [nameof(UiPalette.Negative), nameof(UiPalette.NegativeStrong)], Words),
        ([nameof(UiPalette.DefaultButtonText)], [nameof(UiPalette.DefaultButton)], Words),
        ([nameof(UiPalette.OnAccent)], [nameof(UiPalette.Accent)], Marks),
        ([nameof(UiPalette.Focus)], [nameof(UiPalette.Window), nameof(UiPalette.View)], Marks),
    ];

    /// <summary>The desktop's own pairings, kept so that apps match it.</summary>
    private static readonly HashSet<string> TheDesktopsOwn =
    [
        // Breeze's grey for quiet text, and its light blue.
        "Breeze light: SecondaryText on Window", "Breeze light: SecondaryText on View", "Breeze light: SecondaryText on RowAlternate",
        "Breeze light: SecondaryText on Header", "Breeze light: OnAccent on Accent", "Breeze light: Focus on Window",
        "Breeze light: Focus on View", "Breeze dark: OnAccent on Accent",
        // Adwaita's white on its blue.
        "GTK light: DefaultButtonText on DefaultButton", "GTK dark: DefaultButtonText on DefaultButton",
    ];

    [Fact]
    public void Everything_drawn_can_be_read_or_seen()
    {
        var problems = (from look in Looks
                        from pair in Pairs
                        from drawn in pair.Drawn
                        from under in pair.On
                        let contrast = Contrast(Get(look.Value, drawn), Get(look.Value, under))
                        where contrast < pair.Least
                        select (Name: $"{look.Key}: {drawn} on {under}", Contrast: contrast, pair.Least)).ToList();
        var unexpected = problems.Where(p => !TheDesktopsOwn.Contains(p.Name)).Select(p => $"{p.Name}: {p.Contrast:0.00}, needs {p.Least}");
        Assert.True(!unexpected.Any(), string.Join('\n', unexpected));
        Assert.Equal(TheDesktopsOwn.Order(), problems.Select(p => p.Name).Order()); // no exceptions that aren't needed
    }

    [Fact]
    public void Links_have_the_schemes_colour_where_it_can_be_read()
    {
        var scheme = KdeColors.BreezeLight with { Link = Color.Parse("#0050A0") };
        Assert.Equal(Color.Parse("#0050A0"), UiPalette.FromKde(scheme).Link);
        Assert.NotEqual(Colors.Yellow, UiPalette.FromKde(scheme with { Link = Colors.Yellow }).Link);
        var parsed = KdeColors.Parse("[Colors:Window]\nBackgroundNormal=1,1,1\nForegroundNormal=2,2,2\n[Colors:View]\nForegroundLink=3,4,5\n");
        Assert.Equal(Color.FromRgb(3, 4, 5), parsed?.Link);
    }

    private static Color Get(UiPalette palette, string name) => (Color)typeof(UiPalette).GetProperty(name)!.GetValue(palette)!;

    private static double Contrast(Color a, Color b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);

        static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        static double Linear(byte channel) => channel <= 10 ? channel / 255.0 / 12.92 : Math.Pow((channel / 255.0 + 0.055) / 1.055, 2.4);
    }
}
