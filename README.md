# Windsock

An [Avalonia](https://avaloniaui.net) theme that turns to follow the desktop it runs on. Controls are drawn in the
style of KDE's Breeze, a little more compact, in the desktop's own colours: the active colour scheme on KDE, Adwaita on
GNOME and other GTK desktops, Windows 11's palette and accent on Windows, and Breeze elsewhere. It follows changes
while the app runs.

Windsock is an independent project. It is not affiliated with KDE, GNOME or Microsoft.

## Use

    dotnet add package Windsock.Avalonia

In `App.axaml`, instead of `FluentTheme` (which it includes):

```xml
<Application ... xmlns:windsock="using:Windsock">
  <Application.Styles>
    <windsock:WindsockTheme />
  </Application.Styles>
</Application>
```

In `App.axaml.cs`, after `AvaloniaXamlLoader.Load(this)`:

```csharp
ThemeManager.Start(this);
```

Don't call `WithInterFont()`; the theme uses the desktop's font.

- **Colour picker:** for Avalonia's `ColorPicker`, add the package `Windsock.Avalonia.ColorPicker` and
  `<windsock:WindsockColorPickerTheme />` after the theme.
- **Docked pane:** for `PaneDock`, a pane below other content that is resized by dragging, minimized to its header or
  maximized, add the package `Windsock.Avalonia.Dock` and `<windsock:WindsockDockTheme />` after the theme. Its content is
  what the pane is docked to; set `Pane` and `PaneHeader`, and bind `PaneSize` and `Mode` to remember them.
- **Font:** the family and size are the desktop's UI font: KDE's general font (changes apply while the app runs), the
  interface font on GNOME, Budgie, Pantheon and Unity (read at start), otherwise the system's default at 9 pt on Windows
  and 10 pt elsewhere. For a font of your own, set `ControlContentThemeFontSize` and `ContentControlThemeFontFamily` in
  the app's resources, or `FontSize` and `FontFamily` in a `Window` style. A `DefaultFamilyName` in
  `FontManagerOptions` is kept too.
- **Colours:** use the `Ui...Brush` resources in `Styles/BreezeResources.axaml`, such as
  `{DynamicResource UiSeparatorBrush}`, not fixed colours.
- **Style classes:** `Styles/Breeze.axaml` has classes such as `Button.tool`, `Border.toolBar`, `Border.group`,
  `TextBlock.secondary`, `TextBlock.hint`, `TextBlock.warning` and `TextBlock.error`, `Button.compact`,
  `Button.danger` (with `accent`, solid) and `Border.message` (a warning; with `error`, `success` or `info`, one of those).
- **Badges and tags:** `Border.badge` and `Border.tag` around a `TextBlock`, grey or with `success`, `warning`, `error` or
  `info`. For a tag that can be removed, put the text and an empty `Button.remove` in a `StackPanel`.
- **Panes:** `Border.pane` is a frame without padding, `Border.paneHead` its header strip and `TextBlock.paneTitle` the
  title in it. `Expander.pane` folds up to its header; stack several in a `StackPanel` in a `Border.pane` to share a frame.
- **Lists, trees and tables** have a frame. Set `BorderThickness="0"` on one that fills an area with a frame of its own. `Button.accent` is the default button.
- **A theme setting:** `ThemeManager.Use(ThemeStyle, ThemeMode)`.
- **Brushes of your own:** recolour them from `ThemeManager.Current` on `ThemeManager.Changed`. Controls that draw
  with them can derive from `ThemedControl`.
- **Mica on Windows 11:** `WindowBackdrop.Attach(window)`, with `UiChromeBrush` as the window's background.

`dotnet run --project samples/Gallery` shows the controls.

## Releases

The major version is Avalonia's. Pushing a tag such as `v12.0.0` publishes the packages with that version; see
`.github/workflows/publish.yml` for the one-time setup.

## License

MIT
