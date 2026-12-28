namespace Windsock;

/// <summary>Which desktop's look the windows take.</summary>
public enum ThemeStyle
{
    /// <summary>The desktop the app runs on (Windows; KDE's colour scheme; Adwaita on GTK desktops; Breeze elsewhere).</summary>
    Automatic,
    Windows,
    Kde,
    Gtk,
}

public enum ThemeMode
{
    /// <summary>Light or dark as the desktop is set.</summary>
    Automatic,
    Light,
    Dark,
}
