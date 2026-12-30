using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace Windsock;

/// <summary>
/// The desktop's UI font. The size is in Avalonia's units (96 to the inch), rounded to whole ones as the desktops'
/// default sizes look best: 10 pt is 13. Desktop scaling isn't included: Avalonia already scales windows by it, and by
/// KDE's forced font DPI and GNOME's text scaling, which reach it as Xft.dpi.
/// </summary>
/// <param name="Family">The family's name.</param>
internal sealed record DesktopFont(string Family, double Size)
{
    /// <summary>Plasma's default, which it doesn't write to kdeglobals.</summary>
    public static DesktopFont PlasmaDefault { get; } = new("Noto Sans", 13);

    private static readonly TimeSpan GSettingsTimeout = TimeSpan.FromMilliseconds(500);

    /// <summary>Style words that can follow the family in a Pango font name.</summary>
    private static readonly string[] PangoStyles =
    [
        "Normal", "Regular", "Book", "Roman", "Italic", "Oblique", "Thin", "Ultra-Light", "Light", "Semi-Light", "Medium",
        "Semi-Bold", "Bold", "Ultra-Bold", "Heavy", "Black", "Condensed", "Semi-Condensed", "Expanded", "Semi-Expanded",
    ];

    /// <summary>The font in a kdeglobals file, or null if the file or the font can't be read.</summary>
    public static DesktopFont? LoadKde(string path) => KdeColors.ReadFile(path) is { } text ? ParseKde(text) : null;

    /// <summary>The font in kdeglobals' text: Plasma's default if it names none, null if it can't be read.</summary>
    public static DesktopFont? ParseKde(string kdeglobals)
    {
        if (!KdeColors.ReadIni(kdeglobals).TryGetValue(("General", "font"), out var font))
            return PlasmaDefault;

        // QFont's string: the family, the size in points, the size in pixels, and more. The unused size is -1.
        var parts = font.Split(',');
        if (parts.Length < 3)
            return null;
        return ParseNumber(parts[1]) is > 0 and var points ? Create(parts[0], PointsToPixels(points))
            : ParseNumber(parts[2]) is { } pixels ? Create(parts[0], pixels)
            : null;
    }

    /// <summary>GNOME's font, or null if gsettings is missing, fails or takes too long.</summary>
    public static DesktopFont? LoadGnome() =>
        Run("gsettings", ["get", "org.gnome.desktop.interface", "font-name"], GSettingsTimeout) is { } output ? ParseGnome(output) : null;

    /// <summary>A Pango font name as gsettings prints it, such as 'Adwaita Sans 11'; null if it can't be read.</summary>
    public static DesktopFont? ParseGnome(string output)
    {
        var words = output.Trim().Trim('\'', '"').Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        // Variable fonts' axes, such as "@wght=450", come last.
        words.RemoveAll(w => w.StartsWith('@'));
        if (words.Count < 2)
            return null;

        var last = words[^1];
        var inPixels = last.EndsWith("px", StringComparison.Ordinal);
        if (ParseNumber(inPixels ? last[..^2] : last) is not { } size)
            return null;
        words.RemoveAt(words.Count - 1);
        while (words.Count > 1 && PangoStyles.Contains(words[^1], StringComparer.OrdinalIgnoreCase))
            words.RemoveAt(words.Count - 1);
        return Create(string.Join(' ', words).TrimEnd(','), inPixels ? size : PointsToPixels(size));
    }

    /// <summary>What a program prints, or null if it can't be started, fails or takes longer than the timeout.</summary>
    internal static string? Run(string program, string[] arguments, TimeSpan timeout)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            });
            if (process is null)
                return null;
            var output = process.StandardOutput.ReadToEndAsync();
            if (output.Wait(timeout) && process.WaitForExit(timeout))
                return process.ExitCode == 0 ? output.Result : null;
            process.Kill();
            return null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException or AggregateException)
        {
            return null;
        }
    }

    /// <summary>Null for sizes no desktop would use, and names Avalonia would take for a list or an address of fonts.</summary>
    private static DesktopFont? Create(string family, double pixels)
    {
        family = family.Trim();
        var size = Math.Round(pixels, MidpointRounding.AwayFromZero);
        return family.Length > 0 && family.IndexOfAny([',', '#', '$']) < 0 && size is >= 6 and <= 72 ? new(family, size) : null;
    }

    private static double PointsToPixels(double points) => points * 96 / 72;

    private static double? ParseNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
}
