using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Windsock.Tests;

public static class GalleryApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Gallery.App>().UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>Every control in the gallery may only use colours that come from the desktop's palette.</summary>
public class CoverageTests
{
    // Colours no other look has, so anything left over from Fluent stands out.
    private static readonly UiPalette Odd = UiPalette.FromKde(new KdeColors
    {
        WindowBackground = Color.Parse("#301020"), WindowText = Color.Parse("#F0E8C0"), WindowInactiveText = Color.Parse("#B8A080"),
        HeaderBackground = Color.Parse("#481830"), HeaderInactiveBackground = Color.Parse("#381428"), ViewBackground = Color.Parse("#200818"), ButtonBackground = Color.Parse("#582840"),
        TooltipBackground = Color.Parse("#401028"), SelectionText = Color.Parse("#102000"), Negative = Color.Parse("#FF5010"),
        Positive = Color.Parse("#30E0A0"), Neutral = Color.Parse("#E0C030"), Accent = Color.Parse("#00C878"),
    });

    [Theory]
    [InlineData(null)]
    [InlineData(":pointerover")]
    [InlineData(":pressed")]
    public async Task Every_colour_comes_from_the_palette(string? state)
    {
        using var ui = HeadlessUnitTestSession.StartNew(typeof(GalleryApp));
        var leftovers = await ui.Dispatch(async () =>
        {
            var window = new Gallery.MainWindow();
            window.Show();
            // Twice, because colours that are only read once would keep the first ones.
            ThemeManager.Apply(UiPalette.Breeze(dark: true));
            window.CaptureRenderedFrame();
            ThemeManager.Apply(Odd);
            if (state is not null)
                foreach (var control in window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyEnabled).ToList())
                    ((IPseudoClasses)control.Classes).Set(state, true);
            await Task.Delay(600); // colour transitions
            window.CaptureRenderedFrame();
            return Leftovers(window);
        }, CancellationToken.None);
        Assert.Empty(leftovers);
    }

    private static List<string> Leftovers(Window window)
    {
        var allowed = typeof(UiPalette).GetProperties().Where(p => p.PropertyType == typeof(Color))
            .Select(p => WithoutAlpha((Color)p.GetValue(Odd)!)).ToHashSet();
        allowed.Add(WithoutAlpha(Colors.Teal)); // the colour the gallery's colour picker shows
        var found = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var visual in window.GetVisualDescendants().Where(v => v.IsEffectivelyVisible && v.Name != "PART_TransparencyFallback"))
        {
            foreach (var (part, brush) in Brushes(visual))
            {
                if (brush is not ISolidColorBrush { Color: { A: > 0 } color, Opacity: > 0 } || allowed.Contains(WithoutAlpha(color))) continue;
                var owners = visual.GetSelfAndVisualAncestors().OfType<TemplatedControl>().Take(3).Select(c => c.GetType().Name);
                found.Add($"{string.Join(" < ", owners)}: {visual.GetType().Name}#{visual.Name} {part} {color}");
            }
        }
        return [.. found];
    }

    private static IEnumerable<(string Part, IBrush? Brush)> Brushes(Visual visual) => visual switch
    {
        Border b => [("background", b.Background), ("border", b.BorderThickness == default ? null : b.BorderBrush)],
        ContentPresenter p => [("background", p.Background), ("border", p.BorderThickness == default ? null : p.BorderBrush)],
        Panel p => [("background", p.Background)],
        TextBlock t => [("background", t.Background), ("text", t.Foreground)],
        Shape s => [("fill", s.Fill), ("stroke", s.Stroke)],
        _ => [],
    };

    private static (byte, byte, byte) WithoutAlpha(Color c) => (c.R, c.G, c.B);
}
