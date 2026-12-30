using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Windsock;

/// <summary>
/// Content with a pane docked below it, such as a list over the details of its selected row. The user resizes the pane with the
/// bar between them (dragged far enough down, it is minimized) and minimizes or maximizes it with the buttons in its header.
/// What is hidden stays in the tree, so it keeps its state.
/// </summary>
[TemplatePart("PART_Layout", typeof(Grid), IsRequired = true)]
[TemplatePart("PART_Splitter", typeof(Thumb))]
[TemplatePart("PART_Header", typeof(Control))]
[TemplatePart("PART_MinimizeButton", typeof(Button))]
[TemplatePart("PART_MaximizeButton", typeof(Button))]
[PseudoClasses(":minimized", ":maximized")]
public class PaneDock : ContentControl
{
    public static readonly StyledProperty<object?> PaneProperty = AvaloniaProperty.Register<PaneDock, object?>(nameof(Pane));

    public static readonly StyledProperty<IDataTemplate?> PaneTemplateProperty =
        AvaloniaProperty.Register<PaneDock, IDataTemplate?>(nameof(PaneTemplate));

    public static readonly StyledProperty<object?> PaneHeaderProperty = AvaloniaProperty.Register<PaneDock, object?>(nameof(PaneHeader));

    public static readonly StyledProperty<IDataTemplate?> PaneHeaderTemplateProperty =
        AvaloniaProperty.Register<PaneDock, IDataTemplate?>(nameof(PaneHeaderTemplate));

    public static readonly StyledProperty<PaneMode> ModeProperty =
        AvaloniaProperty.Register<PaneDock, PaneMode>(nameof(Mode), defaultBindingMode: BindingMode.TwoWay, coerce: CoerceMode);

    public static readonly StyledProperty<double> PaneSizeProperty =
        AvaloniaProperty.Register<PaneDock, double>(nameof(PaneSize), 220, defaultBindingMode: BindingMode.TwoWay, validate: IsLength);

    public static readonly StyledProperty<double> MinPaneSizeProperty =
        AvaloniaProperty.Register<PaneDock, double>(nameof(MinPaneSize), 80, validate: IsLength);

    public static readonly StyledProperty<double> MinContentSizeProperty =
        AvaloniaProperty.Register<PaneDock, double>(nameof(MinContentSize), 80, validate: IsLength);

    public static readonly StyledProperty<bool> CanMaximizeProperty = AvaloniaProperty.Register<PaneDock, bool>(nameof(CanMaximize), true);

    private const double KeyStep = 10;
    /// <summary>How far the pointer moves before a press on the bar is a drag, so that a double-click isn't one.</summary>
    private const double DragThreshold = 3;

    private Grid? _layout;
    private Thumb? _splitter;
    private Control? _header;
    private Button? _minimize, _maximize;
    private Drag? _drag;

    /// <summary>A press on the bar: where on it, the height it was pressed at, and the pane's size then.</summary>
    private sealed class Drag(double grip, double start, double size)
    {
        public double Grip => grip;
        public double Start => start;
        public double Size => size;
        public bool Moved { get; set; }
    }

    static PaneDock()
    {
        AffectsMeasure<PaneDock>(ModeProperty, PaneSizeProperty, MinPaneSizeProperty, MinContentSizeProperty);
        CanMaximizeProperty.Changed.AddClassHandler<PaneDock>((dock, _) => dock.CoerceValue(ModeProperty));
    }

    /// <summary>What the pane shows below its header.</summary>
    public object? Pane { get => GetValue(PaneProperty); set => SetValue(PaneProperty, value); }

    public IDataTemplate? PaneTemplate { get => GetValue(PaneTemplateProperty); set => SetValue(PaneTemplateProperty, value); }

    /// <summary>What the header shows before its buttons: a title, or a control with buttons of its own.</summary>
    public object? PaneHeader { get => GetValue(PaneHeaderProperty); set => SetValue(PaneHeaderProperty, value); }

    public IDataTemplate? PaneHeaderTemplate { get => GetValue(PaneHeaderTemplateProperty); set => SetValue(PaneHeaderTemplateProperty, value); }

    /// <summary>Bind it to remember it. <see cref="PaneMode.Maximized"/> counts as open without <see cref="CanMaximize"/>.</summary>
    public PaneMode Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }

    /// <summary>
    /// The pane's height with its header while it is open. Bind it to remember it. In a window too small for it the pane is
    /// lower, and gets its height back with the room.
    /// </summary>
    public double PaneSize { get => GetValue(PaneSizeProperty); set => SetValue(PaneSizeProperty, value); }

    /// <summary>The lowest the user can make the pane. Dragged below half of it, the pane is minimized.</summary>
    public double MinPaneSize { get => GetValue(MinPaneSizeProperty); set => SetValue(MinPaneSizeProperty, value); }

    /// <summary>The height the open pane leaves the content.</summary>
    public double MinContentSize { get => GetValue(MinContentSizeProperty); set => SetValue(MinContentSizeProperty, value); }

    /// <summary>Whether the pane can take the content's place.</summary>
    public bool CanMaximize { get => GetValue(CanMaximizeProperty); set => SetValue(CanMaximizeProperty, value); }

    /// <summary>Minimizes the pane, or opens a minimized one.</summary>
    public void ToggleMinimized() => SetCurrentValue(ModeProperty, Mode == PaneMode.Minimized ? PaneMode.Open : PaneMode.Minimized);

    /// <summary>Maximizes the pane, or gives a maximized one its own height again.</summary>
    public void ToggleMaximized() => SetCurrentValue(ModeProperty, Mode == PaneMode.Maximized ? PaneMode.Open : PaneMode.Maximized);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        Listen(false);
        _layout = e.NameScope.Get<Grid>("PART_Layout");
        _splitter = e.NameScope.Find<Thumb>("PART_Splitter");
        _header = e.NameScope.Find<Control>("PART_Header");
        _minimize = e.NameScope.Find<Button>("PART_MinimizeButton");
        _maximize = e.NameScope.Find<Button>("PART_MaximizeButton");
        Listen(true);
    }

    private void Listen(bool on)
    {
        _drag = null;
        if (_minimize is not null)
        {
            _minimize.Click -= OnMinimize;
            if (on) _minimize.Click += OnMinimize;
        }
        if (_maximize is not null)
        {
            _maximize.Click -= OnMaximize;
            if (on) _maximize.Click += OnMaximize;
        }
        if (_header is not null)
        {
            _header.PointerPressed -= OnHeaderPressed;
            if (on) _header.PointerPressed += OnHeaderPressed;
        }
        if (_splitter is null)
            return;
        _splitter.RemoveHandler(PointerPressedEvent, OnSplitterPressed);
        _splitter.RemoveHandler(PointerMovedEvent, OnSplitterMoved);
        _splitter.RemoveHandler(PointerReleasedEvent, OnSplitterReleased);
        _splitter.PointerCaptureLost -= OnSplitterLost;
        _splitter.DoubleTapped -= OnSplitterDoubleTapped;
        _splitter.KeyDown -= OnSplitterKey;
        if (!on)
            return;
        // The thumb handles these itself, but measures drags from where it is, and it moves.
        _splitter.AddHandler(PointerPressedEvent, OnSplitterPressed, handledEventsToo: true);
        _splitter.AddHandler(PointerMovedEvent, OnSplitterMoved, handledEventsToo: true);
        _splitter.AddHandler(PointerReleasedEvent, OnSplitterReleased, handledEventsToo: true);
        _splitter.PointerCaptureLost += OnSplitterLost;
        _splitter.DoubleTapped += OnSplitterDoubleTapped;
        _splitter.KeyDown += OnSplitterKey;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ModeProperty)
            return;
        PseudoClasses.Set(":minimized", Mode == PaneMode.Minimized);
        PseudoClasses.Set(":maximized", Mode == PaneMode.Maximized);
    }

    /// <summary>Rows: the content, the bar and the pane.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_layout is { RowDefinitions: { Count: 3 } rows })
        {
            Set(rows[0], Mode == PaneMode.Maximized ? new GridLength(0) : GridLength.Star);
            Set(rows[2], Mode switch
            {
                PaneMode.Maximized => GridLength.Star,
                PaneMode.Minimized => GridLength.Auto,
                _ => new GridLength(Math.Min(PaneSize, Room(availableSize.Height))),
            });
        }
        return base.MeasureOverride(availableSize);

        static void Set(RowDefinition row, GridLength height)
        {
            if (row.Height != height)
                row.Height = height;
        }
    }

    /// <summary>The highest the pane can be in a dock of that height.</summary>
    private double Room(double height) => Math.Max(0, height - (_splitter?.Height is > 0 and var bar ? bar : 0) - MinContentSize);

    private void Resize(double size)
    {
        var most = Math.Max(MinPaneSize, Room(Bounds.Height));
        SetCurrentValue(PaneSizeProperty, Math.Round(Math.Clamp(size, MinPaneSize, most)));
        SetCurrentValue(ModeProperty, PaneMode.Open);
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) => ToggleMinimized();

    private void OnMaximize(object? sender, RoutedEventArgs e) => ToggleMaximized();

    /// <summary>A click on a minimized pane's header, beside its buttons, opens it.</summary>
    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || Mode != PaneMode.Minimized || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        e.Handled = true;
        ToggleMinimized();
    }

    private void OnSplitterPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            _drag = new Drag(e.GetPosition(_splitter).Y, e.GetPosition(this).Y, PaneSize);
    }

    private void OnSplitterMoved(object? sender, PointerEventArgs e)
    {
        if (_drag is not { } drag || _splitter is null)
            return;
        var y = e.GetPosition(this).Y;
        if (!drag.Moved && Math.Abs(y - drag.Start) < DragThreshold)
            return;
        drag.Moved = true;
        var size = Bounds.Height - (y - drag.Grip) - _splitter.Bounds.Height;
        if (size >= MinPaneSize / 2)
        {
            Resize(size);
            return;
        }
        // Opened again, it is as high as before the drag.
        SetCurrentValue(PaneSizeProperty, drag.Size);
        SetCurrentValue(ModeProperty, PaneMode.Minimized);
    }

    private void OnSplitterReleased(object? sender, PointerReleasedEventArgs e) => _drag = null;

    private void OnSplitterLost(object? sender, PointerCaptureLostEventArgs e) => _drag = null;

    private void OnSplitterDoubleTapped(object? sender, TappedEventArgs e) => ToggleMinimized();

    private void OnSplitterKey(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up when Mode == PaneMode.Minimized:
            case Key.Enter:
                ToggleMinimized();
                break;
            case Key.Up:
                Resize(PaneSize + KeyStep);
                break;
            case Key.Down when Mode == PaneMode.Open:
                Resize(PaneSize - KeyStep);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private static PaneMode CoerceMode(AvaloniaObject dock, PaneMode mode) =>
        mode == PaneMode.Maximized && !dock.GetValue(CanMaximizeProperty) ? PaneMode.Open : mode;

    private static bool IsLength(double value) => double.IsFinite(value) && value >= 0;
}
