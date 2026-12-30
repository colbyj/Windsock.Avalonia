using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Windsock.Tests;

/// <summary>Read-only fields, splitters, badges and panes.</summary>
[Collection(nameof(Ui))]
public class PieceTests(Ui ui)
{
    [Fact]
    public async Task Read_only_fields_look_apart_from_the_others() => await ui.Run(() =>
    {
        var readOnly = new TextBox { Text = "Text", IsReadOnly = true };
        var cell = new TextBox { Classes = { "cell" }, Text = "Text", IsReadOnly = true };
        var number = new NumericUpDown { Value = 5, IsReadOnly = true };
        var ordinary = new TextBox { Text = "Text" };
        var window = Show(readOnly, cell, number, ordinary);
        var palette = ThemeManager.Current;
        Color Face(Control box) => ColorOf(box.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_BorderElement").Background);
        foreach (var state in new[] { null, ":pointerover" })
        {
            if (state is not null)
                ((IPseudoClasses)readOnly.Classes).Set(state, true);
            window.CaptureRenderedFrame();
            Assert.Equal(palette.Window, Face(readOnly));
        }
        readOnly.Focus();
        window.CaptureRenderedFrame();
        Assert.Equal(palette.Window, Face(readOnly));
        Assert.Equal(palette.Text, ColorOf(readOnly.Foreground));
        Assert.Equal(palette.View, Face(ordinary));
        Assert.Equal(0, Face(cell).A);
        Assert.Equal(palette.Window, ColorOf(number.GetVisualDescendants().OfType<ButtonSpinner>().Single().Background));
        window.Close();
    });

    [Theory]
    [InlineData(6, 100, 2, 28)]
    [InlineData(100, 6, 28, 2)]
    [InlineData(1, 100, 0, 28)]
    public async Task A_splitter_has_a_grip_along_it(double width, double height, double gripWidth, double gripHeight) => await ui.Run(() =>
    {
        var splitter = new GridSplitter { Width = width, Height = height, MinWidth = 0, MinHeight = 0 };
        var window = Show(splitter);
        var grip = splitter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Grip");
        Assert.Equal(new Size(gripWidth, gripHeight), grip.Bounds.Size);
        var rest = ColorOf(splitter.Background);
        ((IPseudoClasses)splitter.Classes).Set(":pointerover", true);
        window.CaptureRenderedFrame();
        Assert.Equal(ThemeManager.Current.AccentHover, ColorOf(splitter.Background));
        Assert.NotEqual(rest, ColorOf(splitter.Background));
        window.Close();
    });

    [Fact]
    public async Task A_tags_cross_can_be_clicked() => await ui.Run(() =>
    {
        var remove = new Button { Classes = { "remove" } };
        var tag = new Border { Classes = { "tag" }, Child = new StackPanel { Children = { new TextBlock { Text = "Tag" }, remove } } };
        var window = Show(tag);
        var clicks = 0;
        remove.Click += (_, _) => clicks++;
        Click(window, remove, new Point(7, 7));
        Assert.Equal(1, clicks);
        Assert.Equal(new Size(14, 14), remove.Bounds.Size);
        Assert.Equal("Remove", AutomationProperties.GetName(remove));
        window.Close();
    });

    [Fact]
    public async Task A_pane_folds_up_to_its_header() => await ui.Run(() =>
    {
        var clicks = 0;
        var command = new Button { Classes = { "tool" }, Content = "Add", [DockPanel.DockProperty] = Dock.Right };
        command.Click += (_, _) => clicks++;
        var pane = new Expander
        {
            Classes = { "pane" }, IsExpanded = true, Content = new Border { Height = 50 },
            Header = new DockPanel { Children = { command, new TextBlock { Text = "Pane" } } },
        };
        var window = Show(pane);
        var header = pane.GetVisualDescendants().OfType<ToggleButton>().First();
        Assert.True(Application.Current!.TryGetResource("BreezePaneHeader", null, out var look));
        Assert.Same(look, header.Theme);
        Assert.True(Application.Current.TryGetResource("UiPaneHeadHeight", null, out var height));
        Assert.Equal(height, header.Bounds.Height);
        Assert.True(pane.Bounds.Height > 85);
        // A button in the header is only itself.
        Click(window, command, new Point(5, 5));
        Assert.Equal(1, clicks);
        Assert.True(pane.IsExpanded);

        Click(window, header, new Point(10, 10));
        window.CaptureRenderedFrame();
        Assert.False(pane.IsExpanded);
        Assert.Equal(height, header.Bounds.Height);
        Assert.Equal(header.Bounds.Height + 2, pane.Bounds.Height);
        pane.IsExpanded = true;
        window.CaptureRenderedFrame();
        Assert.True(header.IsChecked);
        header.Focus();
        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
        Assert.False(pane.IsExpanded);
        window.Close();
    });

    [Fact]
    public async Task Stacked_panes_share_a_frame() => await ui.Run(() =>
    {
        Expander Pane() => new() { Classes = { "pane" }, Header = "Pane" };
        var (first, last) = (Pane(), Pane());
        var window = Show(new Border { Classes = { "pane" }, Child = new StackPanel { Children = { first, last } } });
        Assert.Equal(new Thickness(0, 0, 0, 1), first.BorderThickness);
        Assert.Equal(default, last.BorderThickness);
        window.Close();
    });

    private static Window Show(params Control[] controls)
    {
        var panel = new StackPanel();
        panel.Children.AddRange(controls);
        var window = new Window { Width = 400, Height = 400, Content = panel };
        window.Show();
        window.CaptureRenderedFrame();
        return window;
    }

    private static void Click(Window window, Control control, Point at)
    {
        var point = control.TranslatePoint(at, window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
}
