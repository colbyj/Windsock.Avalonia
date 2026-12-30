using Avalonia.Media;

namespace Windsock;

/// <summary>
/// The colours the UI is drawn with: one desktop's light or dark look (Windows 11, a KDE colour scheme, Breeze).
/// <see cref="ThemeManager"/> picks one to match the OS and writes it into the app's brushes.
/// </summary>
public sealed record UiPalette
{
    public required bool IsDark { get; init; }

    /// <summary>Window and dialog background.</summary>
    public required Color Window { get; init; }
    /// <summary>Menu bar, tool bar, column headers.</summary>
    public required Color Header { get; init; }
    /// <summary>The menu bar and tool bars of a window that isn't active, matching its title bar.</summary>
    public required Color HeaderInactive { get; init; }
    /// <summary>Text fields, lists, group boxes.</summary>
    public required Color View { get; init; }
    public required Color Text { get; init; }
    public required Color SecondaryText { get; init; }
    public required Color DisabledText { get; init; }
    public required Color Frame { get; init; }
    public required Color Separator { get; init; }
    /// <summary>The frame around group boxes.</summary>
    public required Color GroupFrame { get; init; }
    /// <summary>Selection, checked marks.</summary>
    public required Color Accent { get; init; }
    /// <summary>The frame of a focused field: the accent, or on KDE the scheme's own focus colour.</summary>
    public required Color Focus { get; init; }
    /// <summary>Marks drawn on an accent fill (the tick in a check box).</summary>
    public required Color OnAccent { get; init; }
    public required Color Negative { get; init; }
    /// <summary>Success.</summary>
    public required Color Positive { get; init; }
    /// <summary>Warnings.</summary>
    public required Color Neutral { get; init; }
    public required Color ToolTip { get; init; }
    /// <summary>The line along the top of the selected tab (Breeze); transparent for none.</summary>
    public required Color TabMark { get; init; }

    public required Color ButtonTop { get; init; }
    public required Color ButtonBottom { get; init; }
    public required Color ButtonFrameTop { get; init; }
    public required Color ButtonFrameBottom { get; init; }
    public required Color DefaultButtonTop { get; init; }
    public required Color DefaultButtonBottom { get; init; }
    public required Color DefaultButtonFrame { get; init; }
    public required Color DefaultButtonText { get; init; }

    public required Color ScrollTrack { get; init; }
    public required Color ScrollThumb { get; init; }

    /// <summary>A frame under the pointer.</summary>
    public Color AccentHover => Mix(View, Accent, 0.55);
    /// <summary>The background of a hovered item.</summary>
    public Color AccentTint => Mix(View, Accent, IsDark ? 0.25 : 0.18);
    /// <summary>The background of a pressed or selected item.</summary>
    public Color AccentPressed => Mix(View, Accent, IsDark ? 0.4 : 0.3);
    /// <summary>An accent fill or frame under the pointer, and links.</summary>
    public Color AccentStrong => IsDark ? Mix(Focus, Colors.White, 0.2) : Mix(Focus, Colors.Black, 0.15);
    /// <summary>Warning text: <see cref="Neutral"/>, moved towards the text colour as far as reading it takes.</summary>
    public Color NeutralText
    {
        get
        {
            for (var amount = 0.0; amount < 1; amount += 0.05)
            {
                var color = Mix(Neutral, Text, amount);
                if (Contrast(color, View) >= 4.5 && Contrast(color, Window) >= 4.5)
                    return color;
            }
            return Text;
        }
    }

    /// <summary>
    /// Windows 11's own colours (its Fluent design tokens, with frames a little stronger so controls stay visible).
    /// <paramref name="accent"/> is the shade Windows fills controls with (<see cref="WindowsAccent.FillShade"/>).
    /// Like Windows 11's own apps, the menu and tool bars share the window colour (hairlines separate them), dark
    /// cards have no visible frame, and the selected tab has no accent line.
    /// </summary>
    public static UiPalette Windows11(bool dark, Color accent)
    {
        return dark
            ? new UiPalette
            {
                IsDark = true,
                Window = Rgb(0x202020), Header = Rgb(0x202020), HeaderInactive = Rgb(0x202020), View = Rgb(0x2B2B2B),
                Text = Rgb(0xFFFFFF), SecondaryText = Rgb(0xC8C8C8), DisabledText = Rgb(0x6E6E6E),
                Frame = Rgb(0x464646), Separator = Rgb(0x383838), GroupFrame = Rgb(0x2B2B2B),
                Accent = accent, Focus = accent, OnAccent = Rgb(0x000000), Negative = Rgb(0xFF99A4), Positive = Rgb(0x6CCB5F), Neutral = Rgb(0xFCE100), ToolTip = Rgb(0x2C2C2C), TabMark = Colors.Transparent,
                ButtonTop = Rgb(0x353535), ButtonBottom = Rgb(0x2E2E2E),
                ButtonFrameTop = Rgb(0x474747), ButtonFrameBottom = Rgb(0x3A3A3A),
                DefaultButtonTop = accent, DefaultButtonBottom = Mix(accent, Colors.Black, 0.06),
                DefaultButtonFrame = Mix(accent, Colors.Black, 0.12), DefaultButtonText = Rgb(0x000000),
                ScrollTrack = Rgb(0x262626), ScrollThumb = Rgb(0x5E5E5E),
            }
            : new UiPalette
            {
                IsDark = false,
                Window = Rgb(0xF3F3F3), Header = Rgb(0xF3F3F3), HeaderInactive = Rgb(0xF3F3F3), View = Rgb(0xFDFDFD),
                Text = Rgb(0x1B1B1B), SecondaryText = Rgb(0x5E5E5E), DisabledText = Rgb(0xA0A0A0),
                Frame = Rgb(0xD1D1D1), Separator = Rgb(0xE3E3E3), GroupFrame = Rgb(0xD1D1D1),
                Accent = accent, Focus = accent, OnAccent = Rgb(0xFFFFFF), Negative = Rgb(0xC42B1C), Positive = Rgb(0x0F7B0F), Neutral = Rgb(0x9D5D00), ToolTip = Rgb(0xF9F9F9), TabMark = Colors.Transparent,
                ButtonTop = Rgb(0xFDFDFD), ButtonBottom = Rgb(0xF6F6F6),
                ButtonFrameTop = Rgb(0xDDDDDD), ButtonFrameBottom = Rgb(0xC2C2C2),
                DefaultButtonTop = Mix(accent, Colors.White, 0.06), DefaultButtonBottom = accent,
                DefaultButtonFrame = Mix(accent, Colors.Black, 0.15), DefaultButtonText = Rgb(0xFFFFFF),
                ScrollTrack = Rgb(0xEEEEEE), ScrollThumb = Rgb(0xA8A8A8),
            };
    }

    /// <summary>
    /// A KDE colour scheme's colours, with what KDE derives itself (frames, disabled text) mixed from the window
    /// colours the way Breeze does. Its default button is Breeze's: an accent-tinted face in an accent frame.
    /// </summary>
    public static UiPalette FromKde(KdeColors k)
    {
        var window = k.WindowBackground;
        var text = k.WindowText;
        var button = k.ButtonBackground ?? window;
        var dark = Luma(window) < 0.5;
        return new UiPalette
        {
            IsDark = dark,
            Window = window,
            Header = k.HeaderBackground ?? window,
            HeaderInactive = k.HeaderInactiveBackground ?? k.HeaderBackground ?? window,
            View = k.ViewBackground ?? window,
            Text = text,
            SecondaryText = k.WindowInactiveText ?? Mix(window, text, 0.55),
            DisabledText = Mix(window, text, 0.4),
            Frame = Mix(window, text, 0.2),
            Separator = Mix(window, text, 0.12),
            GroupFrame = Mix(window, text, 0.2),
            Accent = k.Accent,
            Focus = k.Focus ?? k.Accent,
            OnAccent = OnKdeAccent(k),
            Negative = k.Negative ?? Rgb(0xDA4453),
            Positive = k.Positive ?? Rgb(0x27AE60),
            Neutral = k.Neutral ?? Rgb(0xF67400),
            ToolTip = k.TooltipBackground ?? k.ViewBackground ?? window,
            TabMark = k.Accent,
            ButtonTop = dark ? Mix(button, Colors.White, 0.04) : Mix(button, Colors.White, 0.3),
            ButtonBottom = dark ? Mix(button, Colors.Black, 0.08) : Mix(button, Colors.Black, 0.04),
            ButtonFrameTop = Mix(window, text, 0.18),
            ButtonFrameBottom = Mix(window, text, 0.28),
            DefaultButtonTop = Mix(button, k.Accent, 0.12),
            DefaultButtonBottom = Mix(button, k.Accent, 0.2),
            DefaultButtonFrame = k.Accent,
            DefaultButtonText = text,
            ScrollTrack = Mix(window, text, 0.05),
            ScrollThumb = Mix(window, text, 0.3),
        };
    }

    /// <summary>
    /// The scheme's selection text is chosen for its selection background. On another accent (the desktop's, with
    /// Breeze's colours), black or white, whichever stands out more.
    /// </summary>
    private static Color OnKdeAccent(KdeColors k)
    {
        if (k.SelectionBackground is { } selection && selection != k.Accent)
            return Contrast(Colors.White, k.Accent) >= Contrast(Colors.Black, k.Accent) ? Colors.White : Colors.Black;
        return k.SelectionText ?? Colors.White;
    }

    /// <summary>Plasma 6's Breeze Light or Breeze Dark, optionally with another accent.</summary>
    public static UiPalette Breeze(bool dark, Color? accent = null)
    {
        var colors = dark ? KdeColors.BreezeDark : KdeColors.BreezeLight;
        return FromKde(accent is { } a ? colors with { Accent = a } : colors);
    }

    /// <summary>
    /// GNOME's Adwaita (libadwaita 1.6's named colours), with the desktop's accent (GNOME's default blue without one).
    /// Adwaita's translucent colours are flattened onto the window colour; its frameless buttons get a faint frame,
    /// as the app's controls are drawn framed everywhere.
    /// </summary>
    public static UiPalette Adwaita(bool dark, Color? accent = null)
    {
        var a = accent ?? Rgb(0x3584E4);
        var window = dark ? Rgb(0x222226) : Rgb(0xFAFAFB);
        var text = dark ? Rgb(0xFFFFFF) : Rgb(0x323233);
        var ink = dark ? Colors.White : Rgb(0x000006);
        var button = Mix(window, ink, dark ? 0.1 : 0.08);
        return new UiPalette
        {
            IsDark = dark,
            Window = window,
            Header = dark ? Rgb(0x2E2E32) : Rgb(0xFFFFFF),
            HeaderInactive = window,
            View = dark ? Rgb(0x1D1D20) : Rgb(0xFFFFFF),
            Text = text,
            SecondaryText = Mix(window, text, 0.55),
            DisabledText = Mix(window, text, 0.45),
            Frame = Mix(window, ink, 0.15),
            Separator = Mix(window, ink, dark ? 0.1 : 0.08),
            GroupFrame = Mix(window, ink, dark ? 0.1 : 0.08),
            Accent = a,
            Focus = a,
            OnAccent = Colors.White,
            Negative = dark ? Rgb(0xFF7B63) : Rgb(0xE01B24),
            Positive = dark ? Rgb(0x8FF0A4) : Rgb(0x2EC27E),
            Neutral = dark ? Rgb(0xF8E45C) : Rgb(0xE5A50A),
            ToolTip = dark ? Rgb(0x36363A) : Rgb(0xFFFFFF),
            TabMark = Colors.Transparent,
            ButtonTop = button,
            ButtonBottom = button,
            ButtonFrameTop = Mix(window, ink, 0.12),
            ButtonFrameBottom = Mix(window, ink, 0.18),
            DefaultButtonTop = a,
            DefaultButtonBottom = a,
            DefaultButtonFrame = Mix(a, Colors.Black, 0.12),
            DefaultButtonText = Colors.White,
            ScrollTrack = Mix(window, ink, 0.04),
            ScrollThumb = Mix(window, ink, 0.3),
        };
    }

    /// <summary><paramref name="amount"/> of the way from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static Color Mix(Color from, Color to, double amount) => Color.FromArgb(
        (byte)Math.Round(from.A + (to.A - from.A) * amount),
        (byte)Math.Round(from.R + (to.R - from.R) * amount),
        (byte)Math.Round(from.G + (to.G - from.G) * amount),
        (byte)Math.Round(from.B + (to.B - from.B) * amount));

    public static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

    private static double Luma(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;

    /// <summary>The WCAG contrast ratio, from 1 to 21.</summary>
    private static double Contrast(Color a, Color b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);

        static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        static double Linear(byte channel)
        {
            var v = channel / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }

    private static Color Rgb(uint rgb) => Color.FromUInt32(0xFF000000 | rgb);
}
