using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;

namespace Windsock.Tests;

[CollectionDefinition(nameof(Ui))]
public class UiCollection : ICollectionFixture<Ui>;

/// <summary>
/// Runs each test's UI code in a new app, all on one thread: Avalonia keeps some objects, such as the underline, for the
/// whole process, and only the thread that made them may draw with them.
/// </summary>
public sealed class Ui : IDisposable
{
    private static readonly FontManagerOptions Fonts = new();
    private static Func<Application> _app = () => new TestApp();

    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.StartNew(typeof(Entry));

    public Task Run(Action test) => Run<TestApp>(test);

    /// <param name="defaultFont">The default font family the app gives its AppBuilder.</param>
    public Task Run<TApp>(Action test, string? defaultFont = null) where TApp : Application, new() =>
        Run<TApp, bool>(() =>
        {
            test();
            return Task.FromResult(true);
        }, defaultFont);

    public Task<T> Run<TApp, T>(Func<Task<T>> test, string? defaultFont = null) where TApp : Application, new()
    {
        _app = () => new TApp();
        Fonts.DefaultFamilyName = defaultFont;
        return _session.Dispatch(test, CancellationToken.None);
    }

    public void Dispose() => _session.Dispose();

    private static class Entry
    {
        /// <summary>The session builds this once, and an app from it for every run.</summary>
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure(() => _app()).With(Fonts).UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
