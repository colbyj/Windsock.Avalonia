using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.LogicalTree;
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
}

[Collection(nameof(Ui))]
public class ThemeTests(Ui ui)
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
            BackgroundNormal=168,140,232
            [Colors:View]
            DecorationFocus=146,110,228
            [General]
            AccentColor=146,110,228
            """);
        Assert.NotNull(colors);
        Assert.Equal(Color.FromRgb(32, 35, 38), colors.WindowBackground);
        Assert.Equal(Color.FromRgb(252, 252, 252), colors.WindowText);
        Assert.Equal(Color.FromRgb(168, 140, 232), colors.Accent);
        Assert.Equal(Color.FromRgb(146, 110, 228), colors.Focus);
        Assert.Null(colors.HeaderBackground);
        Assert.Equal(Color.FromRgb(1, 1, 1), colors.HeaderInactiveBackground);
        Assert.True(UiPalette.FromKde(colors).IsDark);
    }

    [Fact]
    public void A_file_without_a_scheme_gives_none() => Assert.Null(KdeColors.Parse("[General]\nAccentColor=1,2,3\n"));

    [Fact]
    public void Marks_stand_out_on_the_accent()
    {
        // The scheme's own pairing: Plasma's shade of a teal accent, with black text.
        var scheme = KdeColors.BreezeLight with
        {
            Accent = Color.FromRgb(76, 166, 166), SelectionBackground = Color.FromRgb(76, 166, 166), SelectionText = Colors.Black,
        };
        Assert.Equal(Colors.Black, UiPalette.FromKde(scheme).OnAccent);
        // Breeze's colours with another desktop's accent.
        Assert.Equal(Colors.White, UiPalette.Breeze(dark: false).OnAccent);
        Assert.Equal(Colors.White, UiPalette.Breeze(dark: false, Color.FromRgb(0, 90, 90)).OnAccent);
        Assert.Equal(Colors.Black, UiPalette.Breeze(dark: false, Color.FromRgb(250, 220, 60)).OnAccent);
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
        await ui.Run(() =>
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
            Assert.Equal(palette.Selection, ColorOf(box.SelectionBrush));
            Assert.Equal(palette.Selection, ColorOf(selectable.SelectionBrush));
            Assert.Equal(palette.OnSelection, ColorOf(selectable.SelectionForegroundBrush));
            Assert.True(Contrast(ColorOf(warning.Foreground), palette.View) >= 4.5);
            Assert.True(Contrast(ColorOf(warning.Foreground), palette.Window) >= 4.5);
            Assert.True(Contrast(ColorOf(error.Foreground), palette.View) >= 4.5);
            Assert.True(Contrast(ColorOf(error.Foreground), palette.Window) >= 4.5);
            Assert.Equal(palette.OnAccent, ColorOf(count.Foreground));
            Assert.Equal(palette.AccentPressed, RowColor(selected));
            Assert.Equal(palette.AccentTint, RowColor(hovered));
            Assert.True(Contrast(ColorOf(secondary.Foreground), RowColor(selected)) >= 4.5);

            // In the list that has the focus.
            Assert.True(selected.Focus());
            window.CaptureRenderedFrame();
            Assert.Equal(palette.Selection, RowColor(selected));
            Assert.Equal(palette.OnSelection, ColorOf(secondary.Foreground));
            Assert.True(Contrast(ColorOf(secondary.Foreground), RowColor(selected)) >= 4.5);
            window.Close();
        });
    }

    [Fact]
    public async Task Lists_are_framed_unless_they_say_not() => await ui.Run(() =>
    {
        var framed = new TemplatedControl[] { new ListBox(), new TreeView(), new TableView() };
        var bare = new TemplatedControl[] { new ListBox { BorderThickness = default }, new TreeView { BorderThickness = default } };
        var auto = new AutoCompleteBox { ItemsSource = new[] { "One" } };
        var panel = new StackPanel { Children = { auto } };
        panel.Children.AddRange(framed);
        panel.Children.AddRange(bare);
        var window = new Window { Content = panel };
        window.Show();
        window.CaptureRenderedFrame();
        Assert.All(framed, c => Assert.Equal((new Thickness(1), ThemeManager.Current.Frame), (c.BorderThickness, ColorOf(c.BorderBrush))));
        Assert.All(bare, c => Assert.Equal(default, c.BorderThickness));
        // The list in a drop-down, which has a frame already.
        auto.IsDropDownOpen = true;
        var popup = auto.GetVisualDescendants().OfType<Popup>().Single();
        Assert.Equal(default, popup.Child!.GetLogicalDescendants().OfType<ListBox>().Single().BorderThickness);
        window.Close();
    });

    [Fact]
    public void The_full_accent_is_the_selection_where_its_text_is_readable()
    {
        Assert.Equal(Palettes["Windows light"].Accent, Palettes["Windows light"].Selection);
        Assert.Equal(Palettes["Windows dark"].Accent, Palettes["Windows dark"].Selection);
        Assert.Equal(Palettes["Breeze light"].AccentPressed, Palettes["Breeze light"].Selection);
        Assert.Equal(Palettes["GTK light"].AccentPressed, Palettes["GTK light"].Selection);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public async Task Tables_are_compact_and_follow_the_palette(string look) => await ui.Run(() =>
    {
        var palette = Palettes[look];
        ThemeManager.Apply(palette);
        var table = new TableView
        {
            Columns = { new TableViewColumn { Header = "Name", Width = new GridLength(100) } },
            ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 2,
        };
        var window = new Window { Content = table };
        window.Show();
        window.CaptureRenderedFrame();
        TableViewRow Row(int i) => Assert.IsType<TableViewRow>(table.ContainerFromIndex(i));
        Color Back(int i) => ColorOf(Row(i).GetVisualDescendants().OfType<Border>().First().Background);
        // A line of text, which depends on the font, and 2 px above and below.
        Assert.InRange(Row(0).Bounds.Height, 19, 22);
        var header = table.GetVisualDescendants().OfType<TableViewColumnHeadersPresenter>().Single().FindAncestorOfType<Border>()!;
        Assert.InRange(header.Bounds.Height, 21, 25);
        Assert.Equal(palette.Button, ColorOf(header.Background));
        Assert.Equal(palette.RowAlternate, Back(1));
        Assert.Equal(palette.AccentPressed, Back(2));
        Assert.True(Row(2).Focus());
        window.CaptureRenderedFrame();
        Assert.Equal(palette.Selection, Back(2));
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Looks))]
    public async Task Destructive_buttons_and_messages_are_readable_in_every_state(string look) => await ui.Run(() =>
    {
        var palette = Palettes[look];
        ThemeManager.Apply(palette);
        var plain = new Button { Classes = { "danger" }, Content = "Delete" };
        var solid = new Button { Classes = { "accent", "danger" }, Content = "Delete" };
        var messages = new[] { "warning", "error", "success", "info" }.Select(kind => new Border { Classes = { "message", kind }, Child = new TextBlock { Text = "Text" } }).ToList();
        var panel = new StackPanel { Children = { plain, solid } };
        panel.Children.AddRange(messages);
        var window = new Window { Content = panel };
        window.Show();
        foreach (var state in new[] { null, ":pointerover", ":pressed" })
        {
            foreach (var button in new[] { plain, solid })
            {
                if (state is not null)
                    ((IPseudoClasses)button.Classes).Set(state, true);
                window.CaptureRenderedFrame();
                var face = button.GetVisualDescendants().OfType<ContentPresenter>().First();
                Assert.True(Contrast(ColorOf(face.Foreground), ColorOf(face.Background)) >= 4, $"{look} {state} {string.Join(' ', button.Classes)}");
                Assert.NotEqual(palette.Text, ColorOf(plain.GetVisualDescendants().OfType<ContentPresenter>().First().Foreground));
            }
        }
        solid.IsEnabled = false;
        window.CaptureRenderedFrame();
        Assert.Equal(palette.DisabledText, ColorOf(solid.GetVisualDescendants().OfType<ContentPresenter>().First().Foreground));
        Assert.Equal(4, messages.Select(m => ColorOf(m.Background)).Distinct().Count());
        Assert.All(messages, m => Assert.True(Contrast(palette.Text, ColorOf(m.Background)) >= 4.5));
        window.Close();
    });

    [Fact]
    public async Task Only_the_selected_row_of_a_tree_changes_its_text() => await ui.Run(() =>
    {
        TextBlock Text() => new() { Classes = { "secondary" }, Text = "Text" };
        var palette = Palettes["Windows light"];
        ThemeManager.Apply(palette);
        var (parentText, childText) = (Text(), Text());
        var child = new TreeViewItem { Header = childText };
        var parent = new TreeViewItem { Header = parentText, IsExpanded = true, Items = { child } };
        var tree = new TreeView { Items = { parent } };
        var button = new Button();
        var window = new Window { Content = new StackPanel { Children = { tree, button } } };
        window.Show();
        tree.SelectedItem = parent;
        button.Focus();
        window.CaptureRenderedFrame();
        Assert.Equal(palette.Text, ColorOf(parentText.Foreground));
        Assert.Equal(palette.SecondaryText, ColorOf(childText.Foreground));

        parent.Focus();
        window.CaptureRenderedFrame();
        Assert.True(tree.IsKeyboardFocusWithin);
        var row = parent.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_LayoutRoot");
        Assert.Equal(palette.Accent, ColorOf(row.Background));
        Assert.Equal(palette.OnAccent, ColorOf(parentText.Foreground));
        Assert.Equal(palette.SecondaryText, ColorOf(childText.Foreground));
        window.Close();
    });

    [Theory]
    [InlineData("Windows light", 4, true)]
    [InlineData("Breeze light", 5, false)]
    [InlineData("GTK light", 6, false)]
    public async Task Each_look_has_its_shapes(string look, double corner, bool arrows) => await ui.Run(() =>
    {
        // Another look first: shapes change while the app runs.
        ThemeManager.Apply(Palettes[look == "GTK light" ? "Windows light" : "GTK light"]);
        var button = new Button { Content = "OK" };
        var scrollBar = new ScrollBar { Orientation = Avalonia.Layout.Orientation.Vertical, Visibility = ScrollBarVisibility.Visible, Maximum = 10, Height = 100 };
        var slider = new Slider();
        var progress = new ProgressBar();
        var others = new Control[] { new Expander { Header = "More" }, new DatePicker(), new TimePicker() };
        var panel = new StackPanel { Children = { button, scrollBar, slider, progress } };
        panel.Children.AddRange(others);
        var window = new Window { Content = panel };
        window.Show();
        ThemeManager.Apply(Palettes[look]);
        window.CaptureRenderedFrame();
        Assert.Equal(new CornerRadius(corner), button.CornerRadius);
        Assert.Equal(look == "GTK light" ? FontWeight.SemiBold : FontWeight.Normal, button.FontWeight);
        Assert.All(others.SelectMany(c => c.GetVisualDescendants().OfType<Button>()), b => Assert.Equal(FontWeight.Normal, b.FontWeight));
        Assert.Equal(arrows, scrollBar.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == "PART_LineUpButton").IsVisible);
        Assert.Equal(22, slider.Bounds.Height);
        Assert.Equal(new Thickness(1), slider.GetVisualDescendants().OfType<Thumb>().Single().BorderThickness);
        Assert.Equal(6, progress.Bounds.Height);
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Looks))]
    public async Task The_menu_and_tool_bars_follow_the_title_bar(string look)
    {
        var palette = Palettes[look];
        await ui.Run(() =>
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
        });
    }

    [Fact]
    public async Task One_line_of_text_is_centred_and_several_start_at_the_top()
    {
        await ui.Run(() =>
        {
            var one = new TextBox { Text = "Text", Height = 80 };
            var several = new TextBox { Text = "Text", Height = 80, AcceptsReturn = true };
            var window = new Window { Content = new StackPanel { Children = { one, several } } };
            window.Show();
            window.CaptureRenderedFrame();
            Assert.InRange(TextMiddle(one), 37, 43);
            Assert.InRange(TextMiddle(several), 0, 25);
            window.Close();
        });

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
        await ui.Run(() =>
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
        });
    }

    [Theory]
    [InlineData(Avalonia.Layout.Orientation.Vertical)]
    [InlineData(Avalonia.Layout.Orientation.Horizontal)]
    public Task A_scroll_bar_keeps_up_with_the_pointer(Avalonia.Layout.Orientation orientation) => ui.Run(() =>
    {
        var vertical = orientation == Avalonia.Layout.Orientation.Vertical;
        var bar = new ScrollBar { Orientation = orientation, Visibility = ScrollBarVisibility.Visible, Maximum = 10000, ViewportSize = 2000 };
        var window = new Window { Width = 300, Height = 300, Content = bar };
        window.Show();
        window.UpdateLayout();
        var thumb = bar.GetVisualDescendants().OfType<Thumb>().Single();
        var from = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
        Point At(int step) => from + (vertical ? new Point(0, step) : new Point(step, 0));
        window.MouseDown(from, Avalonia.Input.MouseButton.Left);
        for (var step = 1; step <= 100; step++) { window.MouseMove(At(step)); window.UpdateLayout(); }
        var now = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
        window.MouseUp(At(100), Avalonia.Input.MouseButton.Left);
        window.Close();
        Assert.InRange(vertical ? now.Y - from.Y : now.X - from.X, 98, 102);
    });
}
