using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace Windsock.Tests;

/// <summary>What an app with many open things is made of: a sidebar tree, document tabs and icons.</summary>
[Collection(nameof(Ui))]
public class WorkspaceTests(Ui ui)
{
    /// <summary>A sidebar row with everything one can have.</summary>
    private sealed class Row
    {
        public TextBlock Title { get; } = new() { Text = "Title" };
        public TextBlock Note { get; } = new() { Classes = { "secondary" }, Text = "Note", [Grid.ColumnProperty] = 1 };
        public Icon State { get; } = new() { Classes = { "warning" }, IconName = "state-attention", [Grid.ColumnProperty] = 2 };
        public Button Close { get; } = new() { Classes = { "rowAction" }, Content = new Icon { IconName = "window-close" }, [Grid.ColumnProperty] = 3 };
        public TreeViewItem Item { get; }

        public Row(params Row[] below)
        {
            Item = new TreeViewItem
            {
                IsExpanded = true,
                Header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto"), Children = { Title, Note, State, Close } },
            };
            foreach (var row in below)
                Item.Items.Add(row.Item);
        }

        public Border Face => Item.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_LayoutRoot");
        public bool ShowsClose => Close.Opacity == 1 && Close.IsHitTestVisible;
        public (Color, Color, Color, Color) Colours =>
            (ColorOf(Face.Background), ColorOf(Title.Foreground), ColorOf(Note.Foreground), ColorOf(State.Foreground));
    }

    private static (Window Window, TreeView Tree, Button Other) ShowTree(params Row[] rows)
    {
        var tree = new TreeView { Classes = { "sidebar" } };
        foreach (var row in rows)
            tree.Items.Add(row.Item);
        var other = new Button { Content = "Other" };
        var window = new Window { Width = 300, Height = 300, Content = new StackPanel { Children = { tree, other } } };
        window.Show();
        window.CaptureRenderedFrame();
        return (window, tree, other);
    }

    private static UiPalette Light => UiPalette.Windows11(false, Color.Parse("#0067C0"));

    [Fact]
    public async Task Sidebar_rows_reach_both_edges() => await ui.Run(() =>
    {
        var child = new Row();
        var parent = new Row(child);
        var (window, tree, _) = ShowTree(parent);
        Assert.Equal(default, tree.BorderThickness);
        foreach (var row in new[] { parent, child })
        {
            Assert.Equal(new Rect(0, 0, 300, 26), new Rect(row.Face.Bounds.Size));
            Assert.Equal(0, row.Face.TranslatePoint(default, window)!.Value.X);
            // The end of the header is the end of the row, however deep it is.
            Assert.Equal(294, row.Close.TranslatePoint(new Point(20, 0), window)!.Value.X);
        }
        Assert.Equal(20, child.Title.TranslatePoint(default, window)!.Value.X - parent.Title.TranslatePoint(default, window)!.Value.X);
        // Long text gives way to what is at the end.
        child.Title.Text = new string('m', 200);
        window.CaptureRenderedFrame();
        Assert.Equal(294, child.Close.TranslatePoint(new Point(20, 0), window)!.Value.X);
        window.Close();
    });

    /// <summary>Three deep, so that a row's child and grandchild are told apart too.</summary>
    [Fact]
    public async Task Only_the_sidebar_row_itself_is_highlighted() => await ui.Run(() =>
    {
        ThemeManager.Apply(Light);
        var last = new Row();
        var middle = new Row(last);
        var first = new Row(middle);
        Row[] rows = [first, middle, last];
        var (window, tree, other) = ShowTree(first);
        var palette = Light;
        var normal = (Colors.Transparent, palette.Text, palette.SecondaryText, palette.NeutralText);
        foreach (var row in rows)
        {
            tree.SelectedItem = null;
            other.Focus();
            window.MouseMove(row.Title.TranslatePoint(new Point(2, 2), window)!.Value);
            window.CaptureRenderedFrame();
            Assert.Equal((palette.AccentTint, palette.Text, palette.SecondaryText, palette.NeutralText), row.Colours);
            Check(row);

            window.MouseMove(new Point(299, 299));
            tree.SelectedItem = row.Item;
            window.CaptureRenderedFrame();
            Assert.Equal((palette.AccentPressed, palette.Text, palette.Text, palette.NeutralText), row.Colours);
            Check(row);

            row.Item.Focus();
            window.CaptureRenderedFrame();
            Assert.Equal((palette.Selection, palette.OnSelection, palette.OnSelection, palette.OnSelection), row.Colours);
            Assert.Equal(palette.OnSelection, ColorOf(((Icon)row.Close.Content!).Foreground));
            Check(row);
        }

        // One selected and the grandchild under the pointer: the row between is neither.
        tree.SelectedItem = first.Item;
        window.MouseMove(last.Title.TranslatePoint(new Point(2, 2), window)!.Value);
        window.CaptureRenderedFrame();
        Assert.Equal([true, false, true], rows.Select(r => r.ShowsClose));
        Assert.Equal(normal, middle.Colours);
        window.Close();

        void Check(Row active)
        {
            Assert.Equal(rows.Select(r => r == active), rows.Select(r => r.ShowsClose));
            Assert.All(rows.Where(r => r != active), r => Assert.Equal(normal, r.Colours));
        }
    });

    [Fact]
    public async Task A_sidebar_row_shows_the_keyboard_focus() => await ui.Run(() =>
    {
        var child = new Row();
        var parent = new Row(child);
        var (window, tree, _) = ShowTree(parent);
        tree.SelectedItem = parent.Item;
        parent.Item.Focus(NavigationMethod.Tab);
        window.CaptureRenderedFrame();
        Assert.Equal(ThemeManager.Current.Focus, ColorOf(parent.Face.BorderBrush));
        Assert.Equal(0, ColorOf(child.Face.BorderBrush).A);
        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        window.CaptureRenderedFrame();
        Assert.Same(child.Item, tree.SelectedItem);
        Assert.Equal(ThemeManager.Current.Focus, ColorOf(child.Face.BorderBrush));
        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.False(parent.Item.IsExpanded);
        window.Close();
    });

    [Fact]
    public async Task A_row_action_is_clicked_without_selecting_the_row() => await ui.Run(() =>
    {
        var row = new Row();
        var (window, tree, _) = ShowTree(row);
        var clicks = 0;
        row.Close.Click += (_, _) => clicks++;
        Click(window, row.Close);
        Assert.Equal(1, clicks);
        Assert.False(row.Close.IsFocused);
        Assert.Null(tree.SelectedItem);
        window.Close();
    });

    [Fact]
    public async Task Document_tabs_keep_their_width_when_the_cross_shows() => await ui.Run(() =>
    {
        TabStripItem Tab(string title) => new()
        {
            Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Children =
                {
                    new Icon { IconName = "text-x-generic" }, new TextBlock { Text = title, [Grid.ColumnProperty] = 1 },
                    new Button { Classes = { "tabClose" }, [Grid.ColumnProperty] = 2 },
                },
            },
        };
        var tabs = new[] { Tab("A"), Tab("B"), Tab(new string('m', 200)) };
        var strip = new TabStrip { Classes = { "documents" }, SelectedIndex = 0 };
        foreach (var tab in tabs)
            strip.Items.Add(tab);
        var window = new Window { Width = 700, Height = 100, Content = strip, VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Top };
        window.Show();
        window.CaptureRenderedFrame();
        Button Close(TabStripItem tab) => tab.GetVisualDescendants().OfType<Button>().Single();
        IEnumerable<bool> Shown() => tabs.Select(t => Close(t).Opacity == 1 && Close(t).IsHitTestVisible);
        double[] Widths() => [.. tabs.Select(t => t.Bounds.Width)];
        double Middle(TabStripItem tab) => tab.GetVisualDescendants().OfType<TextBlock>().First().TranslatePoint(default, window)!.Value.Y;
        var widths = Widths();
        Assert.Equal(90, widths[0]);
        Assert.InRange(widths[2], 200, 230);
        Assert.Equal([true, false, false], Shown());
        Assert.Equal(Middle(tabs[1]), Middle(tabs[0]));

        window.MouseMove(tabs[1].TranslatePoint(new Point(40, 10), window)!.Value);
        window.CaptureRenderedFrame();
        Assert.Equal([true, true, false], Shown());
        Assert.Equal(widths, Widths());

        var clicks = 0;
        Close(tabs[1]).Click += (_, _) => clicks++;
        Click(window, Close(tabs[1]));
        Assert.Equal(1, clicks);
        Assert.Equal(0, strip.SelectedIndex);
        strip.SelectedIndex = 2;
        window.CaptureRenderedFrame();
        Assert.Equal([false, true, true], Shown());
        Assert.Equal(widths, Widths());
        window.Close();
    });

    [Fact]
    public async Task Every_icon_draws_inside_its_space_and_no_two_alike() => await ui.Run(() =>
    {
        string[] wanted =
        [
            "tab-new", "document-new", "document-open", "view-split-left-right", "folder", "edit-find", "window-close", "list-add",
            "go-down", "go-next", "view-refresh", "utilities-terminal", "text-x-generic", "dialog-messages",
            "state-attention", "state-working", "state-done", "state-asleep", "state-error",
        ];
        Assert.Equal(wanted.Order(), Icon.Names.Order());
        var icon = new Icon { Foreground = Brushes.Black };
        // White around it, so anything drawn outside its 16 pixels shows.
        var window = new Window { Width = 20, Height = 20, Background = Brushes.White, Content = icon };
        window.Show();
        var pictures = new Dictionary<string, string>();
        foreach (var name in wanted)
        {
            icon.IconName = name;
            var pixels = Pixels(window);
            Assert.Contains(pixels, p => p < 100);
            Assert.All(Enumerable.Range(0, 400).Where(i => i % 20 is < 2 or > 17 || i / 20 is < 2 or > 17), i => Assert.True(pixels[i] == 255, name));
            pictures.Add(name, string.Join(',', pixels));
        }
        Assert.Equal(wanted.Length, pictures.Values.Distinct().Count());

        foreach (var unknown in new[] { null, "", "no-such-icon" })
        {
            icon.IconName = unknown;
            Assert.All(Pixels(window), p => Assert.Equal(255, p));
        }
        Assert.Equal(new Size(16, 16), icon.Bounds.Size);
        icon.Size = 12;
        window.CaptureRenderedFrame();
        Assert.Equal(new Size(12, 12), icon.Bounds.Size);
        window.Close();
    });

    [Fact]
    public async Task An_icon_takes_the_text_colour_and_follows_the_theme() => await ui.Run(() =>
    {
        var icon = new Icon { IconName = "state-error" };
        var window = new Window { Width = 20, Height = 20, Content = icon };
        window.Show();
        foreach (var palette in new[] { UiPalette.Breeze(false), UiPalette.Breeze(true) })
        {
            ThemeManager.Apply(palette);
            Assert.Equal(palette.Text, ColorOf(icon.Foreground));
            Assert.Equal(palette.Text.G, Pixels(window)[20 * 5 + 5]); // in the square, off its cross
        }
        window.Close();
    });

    /// <summary>The green of every pixel, by rows.</summary>
    private static byte[] Pixels(Window window)
    {
        window.CaptureRenderedFrame();
        using var frame = window.CaptureRenderedFrame()!;
        using var pixels = ((WriteableBitmap)frame).Lock();
        var green = new byte[pixels.Size.Width * pixels.Size.Height];
        for (var i = 0; i < green.Length; i++)
            green[i] = System.Runtime.InteropServices.Marshal.ReadByte(pixels.Address, i / pixels.Size.Width * pixels.RowBytes + i % pixels.Size.Width * 4 + 1);
        return green;
    }

    private static void Click(Window window, Control control)
    {
        var point = control.TranslatePoint(new Point(10, 10), window)!.Value;
        window.MouseMove(point);
        window.CaptureRenderedFrame(); // it can be clicked once it shows
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
}
