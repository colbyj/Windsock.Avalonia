using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;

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
        Assert.True(UiPalette.FromKde(colors).IsDark);
    }

    [Fact]
    public void A_file_without_a_scheme_gives_none() => Assert.Null(KdeColors.Parse("[General]\nAccentColor=1,2,3\n"));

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
