using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Windsock.Tests;

/// <summary>The desktop's font. Nothing here reads or changes the settings of the desktop the tests run on.</summary>
[Collection(nameof(Ui))]
public class FontTests(Ui ui)
{
    [Theory]
    [InlineData("Noto Sans,10,-1,5,400,0,0,0,0,0,0,0,0,0,0,1", "Noto Sans", 13)]
    [InlineData("Noto Sans,10,-1,5,50,0,0,0,0,0", "Noto Sans", 13)] // Qt 5
    [InlineData("Inter,10.5,-1,5,400,0,0,0,0,0,0,0,0,0,0,1,Regular", "Inter", 14)]
    [InlineData("Noto Sans,12,-1,5,400", "Noto Sans", 16)]
    [InlineData("Ubuntu,-1,15,5,400,0,0,0,0,0", "Ubuntu", 15)] // in pixels
    public void Reads_KDEs_font(string font, string family, double size) =>
        Assert.Equal(new DesktopFont(family, size), DesktopFont.ParseKde($"[Other]\nfont=Wrong,30,-1\n[General]\nfont={font}\n"));

    [Fact]
    public void Without_a_font_in_kdeglobals_it_is_Plasmas_default() =>
        Assert.Equal(new DesktopFont("Noto Sans", 13), DesktopFont.ParseKde("[General]\nAccentColor=1,2,3\n"));

    [Theory]
    [InlineData("")]
    [InlineData("Noto Sans")]
    [InlineData("Noto Sans,ten,-1")]
    [InlineData("Noto Sans,-1,-1,5")]
    [InlineData("Noto Sans,NaN,NaN,5")]
    [InlineData("Noto Sans,5000,-1,5")]
    [InlineData(",10,-1,5")]
    [InlineData("a#b,10,-1,5")]
    public void An_unreadable_KDE_font_gives_none(string font) => Assert.Null(DesktopFont.ParseKde($"[General]\nfont={font}\n"));

    [Fact]
    public void A_missing_kdeglobals_gives_none() =>
        Assert.Null(DesktopFont.LoadKde(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "kdeglobals")));

    [Theory]
    [InlineData("'Adwaita Sans 11'\n", "Adwaita Sans", 15)]
    [InlineData("'Noto Sans  10'\n", "Noto Sans", 13)] // as Plasma writes it
    [InlineData("'Cantarell Bold 11'", "Cantarell", 15)]
    [InlineData("'Sans Italic 14px'", "Sans", 14)]
    [InlineData("'Adwaita Sans, 10.5 @wght=450'", "Adwaita Sans", 14)]
    [InlineData("\"Someone's Sans 9\"", "Someone's Sans", 12)]
    public void Reads_GNOMEs_font(string output, string family, double size) =>
        Assert.Equal(new DesktopFont(family, size), DesktopFont.ParseGnome(output));

    [Theory]
    [InlineData("")]
    [InlineData("''")]
    [InlineData("'Cantarell'")]
    [InlineData("'11'")]
    [InlineData("'Adwaita Sans 0'")]
    public void An_unreadable_GNOME_font_gives_none(string output) => Assert.Null(DesktopFont.ParseGnome(output));

    [Fact]
    public void A_program_that_is_missing_gives_no_output() =>
        Assert.Null(DesktopFont.Run("windsock-no-such-program", [], TimeSpan.FromSeconds(1)));

    [Fact]
    public void A_program_that_fails_or_hangs_gives_no_output()
    {
        if (OperatingSystem.IsWindows())
            return;
        Assert.Equal("ok\n", DesktopFont.Run("sh", ["-c", "echo ok"], TimeSpan.FromSeconds(5)));
        Assert.Null(DesktopFont.Run("sh", ["-c", "echo no; exit 1"], TimeSpan.FromSeconds(5)));
        var clock = Stopwatch.StartNew();
        Assert.Null(DesktopFont.Run("sleep", ["20"], TimeSpan.FromMilliseconds(100)));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task The_font_applies_to_open_windows_whatever_the_look()
    {
        await ui.Run(() =>
        {
            var text = new TextBlock { Text = "Text" };
            var window = new Window { Content = text };
            window.Show();

            ThemeManager.ApplyFont(new DesktopFont("Some Sans", 16));
            ThemeManager.Apply(UiPalette.Windows11(false, Colors.Blue));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(16, text.FontSize);
            Assert.Contains("Some Sans", text.FontFamily.FamilyNames);
            // It isn't installed, so the system's default is drawn.
            Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(text.FontFamily), out var drawn));
            Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(FontFamily.Default), out var standard));
            Assert.Equal(standard.FamilyName, drawn.FamilyName);

            ThemeManager.ApplyFont(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(OperatingSystem.IsWindows() ? 12 : 13, text.FontSize);
            Assert.DoesNotContain("Some Sans", text.FontFamily.FamilyNames);
            window.Close();
        });
    }

    [Theory]
    [InlineData(13)]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(27)]
    public async Task Fixed_heights_fit_the_font(int size) => await ui.Run(() =>
    {
        ThemeManager.ApplyFont(new DesktopFont("Noto Sans", size));
        var menu = new Menu { Items = { new MenuItem { Header = "File" } } };
        var tool = new Button { Classes = { "tool" }, Content = "Tool" };
        var header = new Grid { Classes = { "gridHeader" }, Children = { new TextBlock { Text = "Name" } } };
        var calendar = new Calendar();
        var tree = new TreeView { Classes = { "sidebar" }, Items = { new TreeViewItem { Header = new TextBlock { Text = "Row" } } } };
        var tabs = new TabStrip { Classes = { "documents" }, Items = { new TabStripItem { Content = new TextBlock { Text = "Tab" } } } };
        var window = new Window { Content = new StackPanel { Children = { menu, tool, header, calendar, tree, tabs } } };
        window.Show();
        window.CaptureRenderedFrame();
        if (size <= 16)
            Assert.Equal((26, 26, 22, 26, 32), (menu.Bounds.Height, tool.Bounds.Height, header.Bounds.Height, tree.Bounds.Height, tabs.Bounds.Height));
        foreach (var control in new Control[] { menu, tool, header, calendar, tree, tabs })
        {
            foreach (var text in control.GetVisualDescendants().OfType<TextBlock>())
            {
                var parent = text.GetVisualAncestors().OfType<Control>().First(a => a.Bounds.Height > 0 && a is Button or Grid or MenuItem or TabStripItem);
                Assert.True(text.TextLayout.Height <= parent.Bounds.Height, $"{text.Text} in {parent}: {text.TextLayout.Height} > {parent.Bounds.Height}");
            }
        }
        window.Close();
    });

    [Theory]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(20)]
    public async Task Buttons_and_fields_are_equally_high(int size) => await ui.Run<Gallery.App>(() =>
    {
        ThemeManager.ApplyFont(new DesktopFont("Noto Sans", size));
        var window = new Gallery.MainWindow();
        window.Show();
        window.CaptureRenderedFrame();
        var controls = new[] { "Buttons", "Fields" }.SelectMany(name => window.FindControl<WrapPanel>(name)!.Children)
            .Where(c => c is not HyperlinkButton && !c.Classes.Contains("link") && !(c is TextBox && c.IsSet(Layoutable.HeightProperty))).ToList();
        Assert.True(controls.Count > 20);
        var expected = controls[0].Bounds.Height;
        Assert.Empty(controls.Where(c => c.Bounds.Height != expected).Select(c => $"{c.GetType().Name}: {c.Bounds.Height}, not {expected}"));
        Assert.Single(window.FindControl<WrapPanel>("Choices")!.Children.Select(c => c.Bounds.Height).Distinct());
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_apps_own_font_wins(bool byResource)
    {
        await ui.Run(() =>
        {
            var app = Application.Current!;
            var own = new FontFamily("Own Sans");
            if (byResource)
            {
                app.Resources["ControlContentThemeFontSize"] = 20.0;
                app.Resources["ContentControlThemeFontFamily"] = own;
            }
            else
            {
                app.Styles.Add(new Style(x => x.OfType<Window>())
                {
                    Setters = { new Setter(Window.FontSizeProperty, 20.0), new Setter(Window.FontFamilyProperty, own) },
                });
            }
            var window = new Window();
            window.Show();
            ThemeManager.ApplyFont(new DesktopFont("Some Sans", 16));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(20, window.FontSize);
            Assert.Equal(own, window.FontFamily);
            window.Close();
        });
    }

    [Fact]
    public async Task An_apps_own_default_family_wins()
    {
        await ui.Run<TestApp>(() =>
        {
            ThemeManager.ApplyFont(new DesktopFont("Some Sans", 16));
            Assert.Equal("Own Sans", FontManager.Current.DefaultFontFamily.Name);
            Assert.True(Application.Current!.TryGetResource("ContentControlThemeFontFamily", null, out var family));
            Assert.DoesNotContain("Some Sans", Assert.IsType<FontFamily>(family).FamilyNames);
        }, defaultFont: "Own Sans");
    }
}
