using Avalonia;

namespace Windsock;

/// <summary>How a row of a <c>TreeView.sidebar</c> is drawn. A selected row counts as selected under the pointer too.</summary>
public enum RowState
{
    Normal,
    PointerOver,
    /// <summary>Selected, while the focus is elsewhere.</summary>
    Selected,
    /// <summary>Selected in the tree that has the focus: drawn in the full selection colour.</summary>
    SelectedFocused,
}

/// <summary>
/// The state of the row a control is in, for a <c>TreeView.sidebar</c>. Everything in a row's header inherits it, and the
/// rows below that one don't, which :pointerover and :selected on a TreeViewItem can't tell apart: its children are inside it.
/// An app's own styles can use it as <c>TextBlock.mine[(windsock|SidebarRow.State)=SelectedFocused]</c>.
/// </summary>
public static class SidebarRow
{
    public static readonly AttachedProperty<RowState> StateProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, RowState>("State", typeof(SidebarRow), inherits: true);

    public static RowState GetState(StyledElement element) => element.GetValue(StateProperty);

    /// <summary>For the theme, which sets it on each row.</summary>
    public static void SetState(StyledElement element, RowState value) => element.SetValue(StateProperty, value);
}
