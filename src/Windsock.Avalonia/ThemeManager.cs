using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Windsock;

/// <summary>
/// Matches the UI's colours to the OS and keeps them matched: Windows 11's palette with the system accent on
/// Windows, the active colour scheme on KDE, Adwaita on GNOME and the other GTK desktops, and Breeze (light or dark,
/// with the desktop's accent) elsewhere; or another desktop's look, light or dark, as chosen with <see cref="Use"/>.
/// Colours are written into the brushes defined in Styles/BreezeResources.axaml, so views refer to those brushes and
/// never to colours. An app with brushes of its own recolours them on <see cref="Changed"/>.
/// </summary>
public static class ThemeManager
{
    /// <summary>Windows' default blue, which Avalonia also reports as the accent when a desktop doesn't name one.</summary>
    private static readonly Color WindowsDefaultAccent = Color.FromRgb(0, 120, 215);

    // Fluent's keys, which its window and popup themes read.
    private const string FontSizeKey = "ControlContentThemeFontSize";
    private const string FontFamilyKey = "ContentControlThemeFontFamily";

    private static Application? _app;
    private static FileSystemWatcher? _kdeWatcher;
    private static DispatcherTimer? _kdeDebounce;
    private static ThemeStyle _style;
    private static ThemeMode _mode;

    public static UiPalette Current { get; private set; } = UiPalette.Breeze(dark: false);

    /// <summary>Raised on the UI thread after the colours change, for controls that draw with them.</summary>
    public static event Action? Changed;

    /// <summary>
    /// Applies the OS's colours and UI font, and again whenever they change (GNOME's font is read once).
    /// Call it once the app's XAML, which has to include <see cref="WindsockTheme"/>, is loaded.
    /// </summary>
    public static void Start(Application app)
    {
        _app = app;
        if (app.PlatformSettings is { } platform)
            platform.ColorValuesChanged += (_, _) => Dispatcher.UIThread.Post(Update);
        if (IsKde)
            WatchKdeGlobals();
        ApplyFont(DesktopUiFont());
        Update();
    }

    /// <param name="mica">Windows 11's Mica shows through the chrome (<see cref="WindowBackdrop"/>).</param>
    public static void Apply(UiPalette palette, bool mica = false)
    {
        var app = _app ?? Application.Current ?? throw new InvalidOperationException("No application to theme.");
        Current = palette;

        Set(app, "UiWindowBrush", palette.Window);
        Set(app, "UiHeaderBrush", palette.Header);
        Set(app, "UiChromeBrush", mica ? Colors.Transparent : palette.Window);
        Set(app, "UiChromeHeaderBrush", mica ? Colors.Transparent : palette.Header);
        Set(app, "UiChromeHeaderInactiveBrush", mica ? Colors.Transparent : palette.HeaderInactive);
        Set(app, "UiViewBrush", palette.View);
        Set(app, "UiTextBrush", palette.Text);
        Set(app, "UiSecondaryTextBrush", palette.SecondaryText);
        Set(app, "UiDisabledTextBrush", palette.DisabledText);
        Set(app, "UiFrameBrush", palette.Frame);
        Set(app, "UiSeparatorBrush", palette.Separator);
        Set(app, "UiGroupFrameBrush", palette.GroupFrame);
        Set(app, "UiTabMarkBrush", palette.TabMark);
        Set(app, "UiAccentBrush", palette.Accent);
        Set(app, "UiFocusBrush", palette.Focus);
        Set(app, "UiAccentHoverBrush", palette.AccentHover);
        Set(app, "UiAccentTintBrush", palette.AccentTint);
        Set(app, "UiAccentPressedBrush", palette.AccentPressed);
        Set(app, "UiAccentStrongBrush", palette.AccentStrong);
        Set(app, "UiAccentTextBrush", palette.AccentText);
        Set(app, "UiLinkBrush", palette.Link);
        Set(app, "UiOnAccentBrush", palette.OnAccent);
        Set(app, "UiSelectionBrush", palette.Selection);
        Set(app, "UiOnSelectionBrush", palette.OnSelection);
        Set(app, "UiNegativeBrush", palette.Negative);
        Set(app, "UiNegativeTextBrush", palette.NegativeText);
        Set(app, "UiOnNegativeBrush", palette.OnNegative);
        Set(app, "UiNegativeStrongBrush", palette.NegativeStrong);
        Set(app, "UiNeutralTintBrush", palette.NeutralTint);
        Set(app, "UiNegativeTintBrush", palette.NegativeTint);
        Set(app, "UiPositiveTintBrush", palette.PositiveTint);
        Set(app, "UiPositiveBrush", palette.Positive);
        Set(app, "UiPositiveTextBrush", palette.PositiveText);
        Set(app, "UiNeutralBrush", palette.Neutral);
        Set(app, "UiNeutralTextBrush", palette.NeutralText);
        Set(app, "UiToolTipBrush", palette.ToolTip);
        Set(app, "UiScrollTrackBrush", palette.ScrollTrack);
        Set(app, "UiScrollThumbBrush", palette.ScrollThumb);
        Set(app, "UiDefaultButtonFrameBrush", palette.DefaultButtonFrame);
        Set(app, "UiDefaultButtonTextBrush", palette.DefaultButtonText);
        Set(app, "ButtonBackground", palette.Button);
        Set(app, "ButtonBorderBrush", palette.ButtonFrame);
        Set(app, "AccentButtonBackground", palette.DefaultButton);
        Set(app, "UiButtonOnBrush", palette.ButtonOn);
        Set(app, "UiToolButtonOnBrush", UiPalette.WithAlpha(palette.Text, 0x24));
        Set(app, "UiHeaderLineBrush", palette.HeaderLine);
        Set(app, "UiCheckFillBrush", palette.CheckFill);
        Set(app, "UiMenuHighlightBrush", palette.MenuHighlight);
        Set(app, "UiBarFillBrush", palette.BarFill);
        Set(app, "UiBarTrackBrush", palette.BarTrack);
        Set(app, "UiHandleBrush", palette.Handle);
        Set(app, "UiHandleFrameBrush", palette.HandleFrame);
        Set(app, "UiTabInactiveBrush", palette.TabInactive);
        Set(app, "UiTabHoverBrush", palette.TabHover);
        Set(app, "UiRowAlternateBrush", palette.RowAlternate);

        // Whatever the brushes above don't cover, and dark window title bars.
        var theme = app.Styles.OfType<WindsockTheme>().FirstOrDefault()
            ?? throw new InvalidOperationException("WindsockTheme is missing from the app's styles.");
        ApplyShapes(theme.Resources, palette);
        FluentPalette.Apply(theme.Resources, theme.Fluent, palette);
        app.RequestedThemeVariant = palette.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
        WindowBackdrop.Use(mica);
        Changed?.Invoke();
    }

    /// <summary>What differs between the looks besides colours.</summary>
    private static void ApplyShapes(IResourceDictionary resources, UiPalette palette)
    {
        var r = palette.CornerRadius;
        SetResource(resources, "ControlCornerRadius", new CornerRadius(r));
        SetResource(resources, "OverlayCornerRadius", new CornerRadius(r));
        SetResource(resources, "UiMenuItemCornerRadius", new CornerRadius(r - 1));
        SetResource(resources, "UiTabCornerRadius", new CornerRadius(r, r, 0, 0));
        SetResource(resources, "UiTabPageCornerRadius", new CornerRadius(0, r, r, r));
        SetResource(resources, "UiScrollBarArrows", palette.ScrollArrows);
        SetResource(resources, "UiButtonShadow", palette.FlatButtons ? default : BoxShadows.Parse("0 1 1 0 #18000000"));
        SetResource(resources, "UiButtonFontWeight", palette.FlatButtons ? FontWeight.SemiBold : FontWeight.Normal);
    }

    /// <summary>Uses a chosen look (the desktop's own by default).</summary>
    public static void Use(ThemeStyle style, ThemeMode mode)
    {
        if (style == _style && mode == _mode)
            return;
        _style = style;
        _mode = mode;
        Update();
    }

    /// <summary>
    /// The palette for a chosen look, given the OS's current colour settings. The desktop's accent is used in every
    /// style; light or dark comes from the desktop unless chosen.
    /// </summary>
    public static UiPalette For(PlatformColorValues? values, ThemeStyle style, ThemeMode mode)
    {
        var dark = mode switch
        {
            ThemeMode.Light => false,
            ThemeMode.Dark => true,
            _ => values?.ThemeVariant == PlatformThemeVariant.Dark,
        };
        // Windows always reports its accent; elsewhere this value means the desktop has none.
        var accent = values?.AccentColor1 is { } a && (OperatingSystem.IsWindows() || a != WindowsDefaultAccent) ? a : (Color?)null;

        switch (Resolve(style))
        {
            case ThemeStyle.Windows:
                return UiPalette.Windows11(dark, WindowsAccent.FillShade(dark, accent ?? WindowsDefaultAccent));
            case ThemeStyle.Gtk:
                return UiPalette.Adwaita(dark, accent);
            default:
                // KDE's own colour scheme, unless light or dark was chosen and the scheme is the other. Without one
                // (KDE before a scheme has ever been applied, Qt desktops such as LXQt, anything unrecognised) Breeze.
                if (IsKde && KdeColors.Load(KdeColors.KdeGlobalsPath) is { } scheme
                    && UiPalette.FromKde(scheme) is var palette && (mode == ThemeMode.Automatic || palette.IsDark == dark))
                    return palette;
                return UiPalette.Breeze(dark, accent);
        }
    }

    private static ThemeStyle Resolve(ThemeStyle style) => style == ThemeStyle.Automatic ? DesktopStyle : style;

    /// <summary>The look of the desktop the app runs on.</summary>
    private static ThemeStyle DesktopStyle =>
        OperatingSystem.IsWindows() ? ThemeStyle.Windows
        : IsKde ? ThemeStyle.Kde
        : GtkDesktops.Any(IsDesktop) ? ThemeStyle.Gtk
        : ThemeStyle.Kde;

    private static bool IsKde => IsDesktop("KDE");

    /// <summary>GTK-based desktops, as XDG_CURRENT_DESKTOP names them; their themes are Adwaita or close to it.</summary>
    private static readonly string[] GtkDesktops = ["GNOME", "XFCE", "X-Cinnamon", "MATE", "Budgie", "Pantheon", "Unity", "LXDE"];

    /// <summary>Whether XDG_CURRENT_DESKTOP names this desktop (it's a list, e.g. "ubuntu:GNOME").</summary>
    private static bool IsDesktop(string name) =>
        OperatingSystem.IsLinux()
        && Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") is { } desktop
        && desktop.Split(':').Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Mica only with the Windows look: the other desktops' windows are solid.</summary>
    private static void Update() =>
        Apply(For(_app?.PlatformSettings?.GetColorValues(), _style, _mode), Resolve(_style) == ThemeStyle.Windows && WindowBackdrop.IsSupported);

    /// <summary>
    /// The UI font of the desktop the app runs on, whatever look was chosen; null if it isn't known. Cinnamon, MATE and
    /// Xfce keep theirs elsewhere, so GNOME's setting would be the wrong one there.
    /// </summary>
    private static DesktopFont? DesktopUiFont() =>
        OperatingSystem.IsWindows() ? null
        : IsKde ? DesktopFont.LoadKde(KdeColors.KdeGlobalsPath)
        : GnomeSettingsDesktops.Any(IsDesktop) ? DesktopFont.LoadGnome()
        : null;

    /// <summary>The desktops whose own settings are GNOME's org.gnome.desktop.interface.</summary>
    private static readonly string[] GnomeSettingsDesktops = ["GNOME", "Budgie", "Pantheon", "Unity"];

    /// <summary>
    /// Sets the font in the theme's resources, which the app's own resources and styles override. Without one: the
    /// system's default family at 9 pt on Windows (Segoe UI) and 10 pt elsewhere.
    /// </summary>
    internal static void ApplyFont(DesktopFont? font)
    {
        // Without the theme, Apply explains what's missing.
        if (_app?.Styles.OfType<WindsockTheme>().FirstOrDefault()?.Resources is not { } resources)
            return;

        var size = font?.Size ?? (OperatingSystem.IsWindows() ? 12 : 13);
        SetResource(resources, FontSizeKey, size);
        if (font?.Family is { } name && AppFontOptions()?.DefaultFamilyName is null)
        {
            // Inter comes first as in Fluent: it's there only if the app added it. The last is for a font that isn't installed.
            var family = new FontFamily($"fonts:Inter#Inter, {name}, {FontFamily.DefaultFontFamilyName}");
            SetResource(resources, FontFamilyKey, family);
        }
        else
        {
            resources.Remove(FontFamilyKey);
        }

        // The fixed heights fit a line 22 px high, 16 px text in Noto Sans; larger text needs that much more.
        var line = Math.Ceiling(LineHeight(resources.TryGetValue(FontFamilyKey, out var used) && used is FontFamily drawn ? drawn : FontFamily.Default, size));
        var extra = Math.Max(0, line - 22);
        foreach (var (key, height) in TextHeights)
            SetResource(resources, key, height + extra);
        SetResource(resources, "UiCalendarDayNameHeight", new GridLength(22 + extra));
        // As high as buttons and fields get from a line, their padding and their frame, for the ones without text.
        SetResource(resources, "UiFieldHeight", Math.Max(22, line + 8));
    }

    private static double LineHeight(FontFamily family, double size)
    {
        try
        {
            using var layout = new TextLayout("X", new Typeface(family), size, null);
            return layout.Height;
        }
        catch (InvalidOperationException)
        {
            // The app's default family isn't installed: about what most fonts have.
            return size * 1.36;
        }
    }

    /// <summary>The heights in the resources that hold a line of text, as they are for ordinary font sizes.</summary>
    private static readonly (string Key, double Height)[] TextHeights =
    [
        ("MenuBarHeight", 26), ("UiToolButtonHeight", 26), ("UiGridHeaderHeight", 22), ("UiPaneHeadHeight", 29),
        ("UiSidebarRowHeight", 26), ("UiDocumentTabHeight", 28), ("UiSelectedDocumentTabHeight", 29),
        ("UiCalendarDayHeight", 24),
        ("CheckBoxMinHeight", 22), ("RadioButtonMinHeight", 22),
        ("DatePickerFlyoutPresenterHighlightHeight", 26), ("DatePickerFlyoutPresenterItemHeight", 26),
        ("TimePickerFlyoutPresenterHighlightHeight", 26), ("TimePickerFlyoutPresenterItemHeight", 26),
    ];

    /// <summary>Each change makes the whole app look its resources up again, so only when it is one.</summary>
    private static void SetResource(IResourceDictionary resources, string key, object value)
    {
        if (!resources.TryGetValue(key, out var old) || !value.Equals(old))
            resources[key] = value;
    }

    /// <summary>
    /// The font options the app gave its AppBuilder, whose default family is its own choice. Avalonia has no public way
    /// to ask for them; should this one go away, they count as not given.
    /// </summary>
    private static FontManagerOptions? AppFontOptions()
    {
        var locator = Type.GetType("Avalonia.AvaloniaLocator, Avalonia.Base")?.GetProperty("Current")?.GetValue(null);
        var getService = Type.GetType("Avalonia.IAvaloniaDependencyResolver, Avalonia.Base")?.GetMethod("GetService", [typeof(Type)]);
        return locator is null ? null : getService?.Invoke(locator, [typeof(FontManagerOptions)]) as FontManagerOptions;
    }

    /// <summary>
    /// Plasma rewrites kdeglobals when the colour scheme, accent or font changes; a change between two light (or two
    /// dark) schemes reaches apps only through that file, not through the portal's light/dark setting.
    /// </summary>
    private static void WatchKdeGlobals()
    {
        var path = KdeColors.KdeGlobalsPath;
        if (Path.GetDirectoryName(path) is not { } folder || !Directory.Exists(folder))
            return;

        // Plasma writes the file in a few steps (a temporary file renamed over it); wait for them to settle.
        _kdeDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _kdeDebounce.Tick += (_, _) =>
        {
            _kdeDebounce.Stop();
            ApplyFont(DesktopUiFont());
            Update();
        };
        _kdeWatcher = new FileSystemWatcher(folder, Path.GetFileName(path))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        FileSystemEventHandler changed = (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _kdeDebounce.Stop();
            _kdeDebounce.Start();
        });
        _kdeWatcher.Changed += changed;
        _kdeWatcher.Created += changed;
        _kdeWatcher.Renamed += (s, e) => changed(s, e);
        _kdeWatcher.EnableRaisingEvents = true;
    }

    private static void Set(Application app, string key, Color color) => Find<SolidColorBrush>(app, key).Color = color;

    private static T Find<T>(Application app, string key) where T : class =>
        app.TryGetResource(key, null, out var value) && value is T brush
            ? brush
            : throw new InvalidOperationException($"The theme brush '{key}' is missing or isn't a {typeof(T).Name}. Is WindsockTheme in the app's styles?");
}
