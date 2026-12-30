using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Windsock.Tests;

public sealed class DockApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new WindsockTheme());
        Styles.Add(new WindsockDockTheme());
        ThemeManager.Start(this);
    }
}

[Collection(nameof(Ui))]
public class DockTests(Ui ui)
{
    /// <summary>A dock 400 high with a bar of 6, so the pane's top edge is at 400 less its size.</summary>
    private sealed class Rig
    {
        public Border Main { get; } = new();
        public Border Body { get; } = new();
        public PaneDock Dock { get; }
        public Window Window { get; }

        public Rig(double size = 150)
        {
            Dock = new PaneDock { Content = Main, Pane = Body, PaneHeader = "Pane", PaneSize = size };
            Window = new Window { Width = 300, Height = 400, Content = Dock };
            Window.Show();
            Render();
        }

        public T Part<T>(string name) where T : Control => Dock.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        public double BarTop => Part<Thumb>("PART_Splitter").TranslatePoint(default, Window)!.Value.Y;
        public void Render() => Window.CaptureRenderedFrame();

        public void Drag(params double[] to)
        {
            Window.MouseDown(new Point(150, BarTop + 2), MouseButton.Left);
            foreach (var y in to)
            {
                Window.MouseMove(new Point(150, y + 2));
                Render();
            }
            Window.MouseUp(new Point(150, to[^1] + 2), MouseButton.Left);
            Render();
        }

        public void Click(Control control, Point at)
        {
            var point = control.TranslatePoint(at, Window)!.Value;
            Window.MouseDown(point, MouseButton.Left);
            Window.MouseUp(point, MouseButton.Left);
            Render();
        }

        public void Press(PhysicalKey key)
        {
            Window.KeyPressQwerty(key, RawInputModifiers.None);
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Render();
        }
    }

    private Task Run(Action test) => ui.Run<DockApp>(test);

    [Fact]
    public async Task Dragging_the_bar_resizes_the_pane_between_its_limits() => await Run(() =>
    {
        var rig = new Rig();
        Assert.Equal(244, rig.BarTop);
        rig.Drag(220, 200, 194);
        Assert.Equal((200, 194), (rig.Dock.PaneSize, rig.BarTop));
        rig.Drag(10);
        Assert.Equal((314, 80), (rig.Dock.PaneSize, rig.BarTop)); // the content's 80
        rig.Drag(340);
        Assert.Equal((80, PaneMode.Open), (rig.Dock.PaneSize, rig.Dock.Mode));
        rig.Window.Close();
    });

    [Fact]
    public async Task Dragged_far_down_it_is_minimized_and_opens_as_it_was() => await Run(() =>
    {
        var rig = new Rig();
        rig.Drag(300, 340, 390);
        Assert.Equal((PaneMode.Minimized, 150), (rig.Dock.Mode, rig.Dock.PaneSize));
        Assert.False(rig.Body.IsEffectivelyVisible);
        Assert.Same(rig.Window, TopLevel.GetTopLevel(rig.Body));
        rig.Drag(300);
        Assert.Equal((PaneMode.Open, 94), (rig.Dock.Mode, rig.Dock.PaneSize));
        rig.Window.Close();
    });

    [Fact]
    public async Task The_buttons_and_the_header_change_its_mode() => await Run(() =>
    {
        var rig = new Rig();
        var (minimize, maximize) = (rig.Part<Button>("PART_MinimizeButton"), rig.Part<Button>("PART_MaximizeButton"));
        var header = rig.Part<Border>("PART_Header");
        rig.Click(header, new Point(20, 10));
        Assert.Equal(PaneMode.Open, rig.Dock.Mode);
        rig.Click(minimize, new Point(5, 5));
        Assert.Equal(PaneMode.Minimized, rig.Dock.Mode);
        Assert.Equal(400 - header.Bounds.Height - 6, rig.Main.Bounds.Height);
        rig.Click(header, new Point(20, 10));
        Assert.Equal(PaneMode.Open, rig.Dock.Mode);
        rig.Click(maximize, new Point(5, 5));
        Assert.Equal(PaneMode.Maximized, rig.Dock.Mode);
        Assert.False(rig.Main.IsEffectivelyVisible);
        Assert.Equal(400 - header.Bounds.Height, rig.Body.Bounds.Height);
        rig.Click(maximize, new Point(5, 5));
        Assert.Equal((PaneMode.Open, 244), (rig.Dock.Mode, rig.BarTop));
        rig.Window.Close();
    });

    [Fact]
    public async Task The_bar_works_from_the_keyboard_and_by_double_click() => await Run(() =>
    {
        var rig = new Rig();
        var bar = rig.Part<Thumb>("PART_Splitter");
        Assert.True(bar.Focus());
        rig.Press(PhysicalKey.ArrowUp);
        Assert.Equal(160, rig.Dock.PaneSize);
        rig.Press(PhysicalKey.ArrowDown);
        rig.Press(PhysicalKey.ArrowDown);
        Assert.Equal(140, rig.Dock.PaneSize);
        rig.Press(PhysicalKey.Enter);
        Assert.Equal(PaneMode.Minimized, rig.Dock.Mode);
        rig.Press(PhysicalKey.ArrowDown);
        Assert.Equal((PaneMode.Minimized, 140), (rig.Dock.Mode, rig.Dock.PaneSize));
        rig.Press(PhysicalKey.ArrowUp);
        Assert.Equal((PaneMode.Open, 140), (rig.Dock.Mode, rig.Dock.PaneSize));
        rig.Click(bar, new Point(100, 3));
        rig.Click(bar, new Point(100, 3));
        Assert.Equal((PaneMode.Minimized, 140), (rig.Dock.Mode, rig.Dock.PaneSize));
        rig.Window.Close();
    });

    [Fact]
    public async Task A_small_window_lowers_the_pane_only_while_it_is_small() => await Run(() =>
    {
        var rig = new Rig(300);
        rig.Window.Height = 200;
        rig.Render();
        Assert.Equal((300, 80), (rig.Dock.PaneSize, rig.BarTop));
        rig.Window.Height = 400;
        rig.Render();
        Assert.Equal(94, rig.BarTop);
        rig.Window.Close();
    });

    [Fact]
    public async Task Without_CanMaximize_it_never_is() => await Run(() =>
    {
        var rig = new Rig();
        rig.Dock.Mode = PaneMode.Maximized;
        rig.Dock.CanMaximize = false;
        Assert.Equal(PaneMode.Open, rig.Dock.Mode);
        rig.Render();
        Assert.False(rig.Part<Button>("PART_MaximizeButton").IsVisible);
        rig.Dock.ToggleMaximized();
        Assert.Equal(PaneMode.Open, rig.Dock.Mode);
        rig.Window.Close();
    });
}
