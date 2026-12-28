using Avalonia;
using Avalonia.Controls;

namespace Windsock;

/// <summary>
/// A custom-drawn control that draws with the theme's brushes: those are recoloured in place when the OS theme
/// changes, so it only needs drawing again, while it's on screen.
/// </summary>
public abstract class ThemedControl : Control
{
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Changed += InvalidateVisual;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ThemeManager.Changed -= InvalidateVisual;
    }
}
