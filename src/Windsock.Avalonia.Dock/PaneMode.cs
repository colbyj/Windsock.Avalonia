namespace Windsock;

/// <summary>How a <see cref="PaneDock"/> shows its pane.</summary>
public enum PaneMode
{
    /// <summary>Below the content, at its own height.</summary>
    Open,
    /// <summary>Only its header, at the bottom edge.</summary>
    Minimized,
    /// <summary>In place of the content.</summary>
    Maximized,
}
