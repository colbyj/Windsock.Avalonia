using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace Windsock;

/// <summary>
/// A small icon by its freedesktop name, drawn in the text colour around it. The shapes are Windsock's own: outlines a pixel
/// wide on a grid of 16, in the manner of Breeze's. A name it doesn't have leaves the space empty.
/// </summary>
/// <remarks>
/// The name is not called Name: XAML gives that to every control, as its name in code, where "tab-new" isn't one.
/// </remarks>
public sealed class Icon : ThemedControl
{
    public static readonly StyledProperty<string?> IconNameProperty = AvaloniaProperty.Register<Icon, string?>(nameof(IconName));
    public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<Icon, double>(nameof(Size), Grid,
        validate: size => double.IsFinite(size) && size >= 0);
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<Icon>();

    private const double Grid = 16;

    static Icon()
    {
        AffectsMeasure<Icon>(SizeProperty);
        AffectsRender<Icon>(IconNameProperty, SizeProperty, ForegroundProperty);
        HorizontalAlignmentProperty.OverrideDefaultValue<Icon>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<Icon>(VerticalAlignment.Center);
    }

    /// <summary>One of <see cref="Names"/>, such as "document-open".</summary>
    public string? IconName { get => GetValue(IconNameProperty); set => SetValue(IconNameProperty, value); }

    /// <summary>The width and height. Lines are sharpest at 16 and its multiples.</summary>
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Inherited, like a TextBlock's.</summary>
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <summary>The names there are icons for.</summary>
    public static IReadOnlyCollection<string> Names => Shapes.Keys;

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public override void Render(DrawingContext context)
    {
        if (IconName is not { } name || Foreground is not { } brush || !Shapes.TryGetValue(name, out var shape))
            return;
        // The gaps between the lines belong to it too, for a tooltip.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var corner = new Vector((Bounds.Width - Size) / 2, (Bounds.Height - Size) / 2);
        using (context.PushTransform(Matrix.CreateScale(Size / Grid, Size / Grid) * Matrix.CreateTranslation(corner)))
        {
            if (shape.LineWidth > 0)
                context.DrawGeometry(null, new Pen(brush, shape.LineWidth), shape.Geometry);
            else
                context.DrawGeometry(brush, null, shape.Geometry);
        }
    }

    /// <summary>Lines of a width, or without one, a filled area.</summary>
    private sealed class Shape(double lineWidth, string path)
    {
        private Geometry? _geometry;

        public double LineWidth => lineWidth;
        public Geometry Geometry => _geometry ??= Geometry.Parse(path);
    }

    private static Shape Lines(string path, double width = 1) => new(width, path);
    private static Shape Area(string path) => new(0, "F0 " + path);

    /// <summary>Coordinates end in .5 where a line one wide should fill whole pixels; slanted lines run through their middles.</summary>
    private static readonly Dictionary<string, Shape> Shapes = new(StringComparer.Ordinal)
    {
        // A tab standing on its strip, with a plus in it.
        ["tab-new"] = Lines("M0,13.5 H2.5 V4.5 A2,2 0 0 1 4.5,2.5 H10.5 A2,2 0 0 1 12.5,4.5 V13.5 H15 M7.5,5 V12 M4,8.5 H11"),
        // A page with a turned corner, and a plus at its foot.
        ["document-new"] = Lines("M8,14.5 H2.5 V1.5 H8.5 L12.5,5.5 V8 M8.5,1.5 V5.5 H12.5 M11.5,9 V16 M8,12.5 H15"),
        // A folder with its front let down.
        ["document-open"] = Lines("M2.5,13 V3.5 H6.5 L8.5,5.5 H12.5 V7 M2.5,13.5 H12.5 L14.5,7.5 H4.5 Z"),
        ["view-split-left-right"] = Lines("M1.5,2.5 H13.5 V13.5 H1.5 Z M7.5,3 V13"),
        ["folder"] = Lines("M1.5,13.5 V3.5 H6.5 L8.5,5.5 H14.5 V13.5 Z"),
        ["edit-find"] = Lines("M11,6.5 A4.5,4.5 0 1 1 2,6.5 A4.5,4.5 0 1 1 11,6.5 Z M9.7,9.7 L14.2,14.2"),
        ["window-close"] = Lines("M3.5,3.5 L12.5,12.5 M12.5,3.5 L3.5,12.5"),
        ["list-add"] = Lines("M7.5,2 V13 M2,7.5 H13"),
        ["go-down"] = Lines("M3.5,5.5 L8,10 L12.5,5.5"),
        ["go-next"] = Lines("M5.5,3.5 L10,8 L5.5,12.5"),
        ["view-refresh"] = Lines("M13.2,9.8 A5.5,5.5 0 1 1 13,5.5 M13.5,2 V5.5 H10"),
        // A window with a prompt and a cursor.
        ["utilities-terminal"] = Lines("M1.5,2.5 H14.5 V13.5 H1.5 Z M4.5,5.5 L7,8 L4.5,10.5 M8,10.5 H12"),
        ["text-x-generic"] = Lines("M2.5,1.5 H8.5 L12.5,5.5 V14.5 H2.5 Z M8.5,1.5 V5.5 H12.5 M5,8.5 H10 M5,10.5 H10 M5,12.5 H8"),
        ["dialog-messages"] = Lines("M1.5,2.5 H14.5 V11.5 H7.5 L4.5,14.5 V11.5 H1.5 Z M4,5.5 H12 M4,8.5 H9"),

        // States. Each has an outline of its own, so they differ without their colours: a disc with an exclamation mark, an
        // open ring, a tick, a crescent and a square with a cross.
        ["state-attention"] = Area("M8,1.5 A6.5,6.5 0 1 1 8,14.5 A6.5,6.5 0 1 1 8,1.5 Z M7,4 V9 H9 V4 Z M7,10 V12 H9 V10 Z"),
        ["state-working"] = Lines("M8,3 A5,5 0 1 0 13,8", 2),
        ["state-done"] = Lines("M2.5,8.5 L6.5,12.5 L13.5,4", 2),
        ["state-asleep"] = Area("M6.5,2 A6.2,6.2 0 1 0 14,9.5 A6,6 0 0 1 6.5,2 Z"),
        ["state-error"] = Area("M2,2 H14 V14 H2 Z M8,6.6 L5.6,4.2 L4.2,5.6 L6.6,8 L4.2,10.4 L5.6,11.8 L8,9.4 L10.4,11.8 L11.8,10.4 L9.4,8 L11.8,5.6 L10.4,4.2 Z"),
    };
}
