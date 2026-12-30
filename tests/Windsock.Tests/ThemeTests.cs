using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Windsock.Tests;

public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new WindsockTheme());
        ThemeManager.Start(this);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>().UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public class ThemeTests
{
    [Fact]
    public void Reads_a_scheme_with_its_custom_accent()
    {
        var colors = KdeColors.Parse("""
            [Colors:Header][Inactive]
            BackgroundNormal=1,1,1
            [Colors:Window]
            BackgroundNormal=32,35,38
            ForegroundNormal[$e]=#fcfcfc
            [Colors:Selection]
            BackgroundNormal=61,174,233
            [General]
            AccentColor=146,110,228
            """);
        Assert.NotNull(colors);
        Assert.Equal(Color.FromRgb(32, 35, 38), colors.WindowBackground);
        Assert.Equal(Color.FromRgb(252, 252, 252), colors.WindowText);
        Assert.Equal(Color.FromRgb(146, 110, 228), colors.Accent);
        Assert.Null(colors.HeaderBackground);
        Assert.Equal(Color.FromRgb(1, 1, 1), colors.HeaderInactiveBackground);
        Assert.True(UiPalette.FromKde(colors).IsDark);
    }

    [Fact]
    public void A_file_without_a_scheme_gives_none() => Assert.Null(KdeColors.Parse("[General]\nAccentColor=1,2,3\n"));

    [Theory]
    [InlineData("0,128,128", "76,166,166", "#FFFFFF")] // Plasma's lighter selection has black text
    [InlineData("250,220,60", "120,100,20", "#000000")]
    [InlineData("76,166,166", "76,166,166", "#010203")] // the scheme's own pairing is kept
    public void Marks_stand_out_on_a_custom_accent(string accent, string selection, string expected)
    {
        var colors = KdeColors.Parse($"""
            [Colors:Window]
            BackgroundNormal=239,240,241
            ForegroundNormal=35,38,41
            [Colors:Selection]
            BackgroundNormal={selection}
            ForegroundNormal={(expected == "#010203" ? "1,2,3" : expected == "#FFFFFF" ? "0,0,0" : "255,255,255")}
            [General]
            AccentColor={accent}
            """);
        Assert.Equal(Color.Parse(expected), UiPalette.FromKde(colors!).OnAccent);
    }

    public static TheoryData<string> Looks => [.. Palettes.Keys];

    private static readonly Dictionary<string, UiPalette> Palettes = new()
    {
        ["Windows light"] = UiPalette.Windows11(false, Color.Parse("#0067C0")),
        ["Windows dark"] = UiPalette.Windows11(true, Color.Parse("#4CC2FF")),
        ["Breeze light"] = UiPalette.Breeze(false),
        ["Breeze dark"] = UiPalette.Breeze(true),
        ["GTK light"] = UiPalette.Adwaita(false),
        ["GTK dark"] = UiPalette.Adwaita(true),
    };

    [Theory]
    [MemberData(nameof(Looks))]
    public async Task Text_is_readable(string look)
    {
        var palette = Palettes[look];
        using var ui = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        await ui.Dispatch(() =>
        {
            var box = new TextBox { Text = "Text" };
            var selectable = new SelectableTextBlock { Text = "Text" };
            var warning = new TextBlock { Classes = { "warning" }, Text = "Warning" };
            var error = new TextBlock { Classes = { "error" }, Text = "Error" };
            var count = new TextBlock { Text = "3" };
            var secondary = new TextBlock { Classes = { "secondary" }, Text = "Selected" };
            var selected = new ListBoxItem { Content = secondary, IsSelected = true };
            var hovered = new ListBoxItem { Content = "Hovered" };
            var window = new Window
            {
                Content = new StackPanel
                {
                    Children = { box, selectable, warning, error, new Border { Classes = { "countBadge" }, Child = count }, new ListBox { Items = { selected, hovered } } },
                },
            };
            window.Show();
            ThemeManager.Apply(palette);
            ((IPseudoClasses)hovered.Classes).Set(":pointerover", true);
            window.CaptureRenderedFrame();

            Assert.True(Contrast(ColorOf(box.SelectionForegroundBrush ?? box.Foreground), ColorOf(box.SelectionBrush)) >= 4.5);
            Assert.Equal(palette.AccentPressed, ColorOf(box.SelectionBrush));
            Assert.Equal(palette.AccentPressed, ColorOf(selectable.SelectionBrush));
            Assert.True(Contrast(ColorOf(warning.Foreground), palette.View) >= 4.5);
            Assert.True(Contrast(ColorOf(warning.Foreground), palette.Window) >= 4.5);
            Assert.Equal(palette.Negative, ColorOf(error.Foreground));
            Assert.Equal(palette.OnAccent, ColorOf(count.Foreground));
            Assert.Equal(palette.AccentPressed, RowColor(selected));
            Assert.Equal(palette.AccentTint, RowColor(hovered));
            Assert.True(Contrast(ColorOf(secondary.Foreground), RowColor(selected)) >= 4.5);
            window.Close();
        }, CancellationToken.None);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public async Task The_menu_and_tool_bars_follow_the_title_bar(string look)
    {
        var palette = Palettes[look];
        using var ui = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        await ui.Dispatch(() =>
        {
            var menu = new Menu { Items = { new MenuItem { Header = "File" } } };
            var toolBar = new Border { Classes = { "toolBar" } };
            // Shown without the focus: headless windows gain it but never lose it to another.
            var window = new Window { ShowActivated = false, Content = new StackPanel { Children = { menu, toolBar } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ThemeManager.Apply(palette);
            Assert.False(window.IsActive);
            Assert.Equal(palette.HeaderInactive, ColorOf(menu.Background));
            Assert.Equal(palette.HeaderInactive, ColorOf(toolBar.Background));

            window.Activate();
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.IsActive);
            Assert.Equal(palette.Header, ColorOf(menu.Background));
            Assert.Equal(palette.Header, ColorOf(toolBar.Background));
            window.Close();
        }, CancellationToken.None);
    }

    [Fact]
    public async Task One_line_of_text_is_centred_and_several_start_at_the_top()
    {
        using var ui = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        await ui.Dispatch(() =>
        {
            var one = new TextBox { Text = "Text", Height = 80 };
            var several = new TextBox { Text = "Text", Height = 80, AcceptsReturn = true };
            var window = new Window { Content = new StackPanel { Children = { one, several } } };
            window.Show();
            window.CaptureRenderedFrame();
            Assert.InRange(TextMiddle(one), 37, 43);
            Assert.InRange(TextMiddle(several), 0, 25);
            window.Close();
        }, CancellationToken.None);

        static double TextMiddle(TextBox box)
        {
            var presenter = box.GetVisualDescendants().OfType<TextPresenter>().Single();
            return presenter.TranslatePoint(default, box)!.Value.Y + presenter.TextLayout.Height / 2;
        }
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color RowColor(ListBoxItem row) => ColorOf(row.GetVisualDescendants().OfType<ContentPresenter>().First().Background);

    /// <summary>The WCAG contrast ratio: 4.5 is enough for ordinary text.</summary>
    private static double Contrast(Color a, Color b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);

        static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        static double Linear(byte channel) => channel <= 10 ? channel / 255.0 / 12.92 : Math.Pow((channel / 255.0 + 0.055) / 1.055, 2.4);
    }

    [Fact]
    public async Task Every_look_recolours_the_controls()
    {
        using var ui = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        await ui.Dispatch(() =>
        {
            var scrollBar = new ScrollBar { Visibility = ScrollBarVisibility.Visible, Maximum = 10 };
            var window = new Window { Content = new StackPanel { Children = { new Button { Content = "OK" }, new CheckBox(), scrollBar } } };
            window.Show();
            var changes = 0;
            ThemeManager.Changed += () => changes++;
            foreach (var palette in new[] { UiPalette.Breeze(false), UiPalette.Breeze(true), UiPalette.Adwaita(false), UiPalette.Adwaita(true),
                         UiPalette.Windows11(false, Colors.Blue), UiPalette.Windows11(true, Colors.Blue) })
            {
                ThemeManager.Apply(palette);
                Assert.Equal(palette.Window, Assert.IsAssignableFrom<ISolidColorBrush>(window.Background).Color);
                Assert.Equal(palette.IsDark ? ThemeVariant.Dark : ThemeVariant.Light, window.ActualThemeVariant);
                Assert.NotNull(window.CaptureRenderedFrame());
            }
            Assert.Equal(6, changes);
            // The theme's own template, not Fluent's.
            Assert.True(Application.Current!.TryGetResource(typeof(ScrollBar), null, out var theme));
            Assert.Same(theme, scrollBar.GetValue(StyledElement.ThemeProperty) ?? theme);
            Assert.True(Application.Current.TryGetResource("BreezeScrollBarThumb", null, out _));
        }, CancellationToken.None);
    }
}
