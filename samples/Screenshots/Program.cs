using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Windsock;

namespace Screenshots;

/// <summary>Draws the README's screenshots, one window in every look: dotnet run --project samples/Screenshots -- docs</summary>
public sealed class App : Application
{
    public static void Main(string[] args)
    {
        var folder = args.Length > 0 ? args[0] : "docs";
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        var window = new SampleWindow();
        window.Show();
        window.SetRenderScaling(1.5);
        foreach (var (name, palette) in new[]
                 {
                     ("kde-light", UiPalette.Breeze(false)), ("kde-dark", UiPalette.Breeze(true)),
                     ("windows-light", UiPalette.Windows11(false, Color.Parse("#0067C0"))), ("windows-dark", UiPalette.Windows11(true, Color.Parse("#4CC2FF"))),
                     ("gnome-light", UiPalette.Adwaita(false)), ("gnome-dark", UiPalette.Adwaita(true)),
                 })
        {
            ThemeManager.Apply(palette);
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;
            frame.Save(Path.Combine(folder, name + ".png"), new PngBitmapEncoderOptions());
        }
    }

    public override void Initialize()
    {
        Styles.Add(new WindsockTheme());
        Styles.Add(new WindsockDockTheme());
        ThemeManager.Start(this);
    }
}
