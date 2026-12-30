using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Windsock;

namespace Screenshots;

/// <summary>Draws the README's screenshots, one window in every look, light and dark: dotnet run --project samples/Screenshots -- docs</summary>
public sealed class App : Application
{
    public static void Main(string[] args)
    {
        var folder = args.Length > 0 ? args[0] : "docs";
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        var window = new SampleWindow();
        window.Show();
        window.SetRenderScaling(Scale);
        Save("kde", UiPalette.Breeze(false), UiPalette.Breeze(true));
        Save("windows", UiPalette.Windows11(false, Color.Parse("#0067C0")), UiPalette.Windows11(true, Color.Parse("#4CC2FF")));
        Save("gnome", UiPalette.Adwaita(false), UiPalette.Adwaita(true));

        void Save(string name, UiPalette light, UiPalette dark)
        {
            using var picture = Split(Draw(light), Draw(dark));
            picture.Save(Path.Combine(folder, name + ".png"), new PngBitmapEncoderOptions());
        }

        Bitmap Draw(UiPalette palette)
        {
            ThemeManager.Apply(palette);
            window.CaptureRenderedFrame();
            return window.CaptureRenderedFrame()!;
        }
    }

    /// <summary>Twice the size it is shown at, so it stays sharp on scaled displays.</summary>
    private const double Scale = 2;

    /// <summary>One picture of both, the light one left of a slanted line and the dark one right of it.</summary>
    private static RenderTargetBitmap Split(Bitmap light, Bitmap dark)
    {
        var (width, height) = (light.PixelSize.Width, light.PixelSize.Height);
        var (top, bottom) = (new Point(width * 0.62, 0), new Point(width * 0.42, height));
        var all = new Rect(0, 0, width, height);
        var picture = new RenderTargetBitmap(light.PixelSize);
        using var context = picture.CreateDrawingContext();
        context.DrawImage(light, all, all);
        using (context.PushGeometryClip(new PolylineGeometry([top, new Point(width, 0), new Point(width, height), bottom], true)))
            context.DrawImage(dark, all, all);
        context.DrawLine(new Pen(Brushes.Gray, Scale), top, bottom);
        return picture;
    }

    public override void Initialize()
    {
        Styles.Add(new WindsockTheme());
        Styles.Add(new WindsockDockTheme());
        ThemeManager.Start(this);
    }
}
