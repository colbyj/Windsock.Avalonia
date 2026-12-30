# Windsock

[![NuGet](https://img.shields.io/nuget/v/Windsock.Avalonia?label=Windsock.Avalonia)](https://www.nuget.org/packages/Windsock.Avalonia)
[![NuGet](https://img.shields.io/nuget/v/Windsock.Avalonia.ColorPicker?label=ColorPicker)](https://www.nuget.org/packages/Windsock.Avalonia.ColorPicker)
[![NuGet](https://img.shields.io/nuget/v/Windsock.Avalonia.Dock?label=Dock)](https://www.nuget.org/packages/Windsock.Avalonia.Dock)

**An [Avalonia](https://avaloniaui.net) theme that turns to follow the desktop it runs on.**

A windsock swings round to whichever way the breeze is blowing. This one does it for your app: the controls are drawn in
the style of KDE's *Breeze*, and they take on the colours, accent and font of whatever desktop they find themselves on.
When the user changes their colour scheme or switches to dark, the app turns with it while it runs.

**KDE**

![KDE, light and dark](https://raw.githubusercontent.com/colbyj/Windsock.Avalonia/main/docs/kde.png)

**Windows**

![Windows, light and dark](https://raw.githubusercontent.com/colbyj/Windsock.Avalonia/main/docs/windows.png)

**GNOME**

![GNOME, light and dark](https://raw.githubusercontent.com/colbyj/Windsock.Avalonia/main/docs/gnome.png)

*The same window in each look, drawn with one font. In use, each has its desktop's own.*

## Why Windsock

- **Made for the desktop.** Rows, fields and buttons are compact, scroll bars stay put, and nothing is sized for a thumb.
- **At home on each desktop, without a copy of each.** On KDE it reads the active colour scheme, on Windows 11 it takes the
  system palette and accent, and on GNOME and other GTK desktops it uses Adwaita's colours. Anywhere else you get Breeze.
- **One set of controls.** Shapes and sizes hardly change between desktops, so a layout that works on one works on all.
- **Readable.** Tests check the contrast of text in every look. The few exceptions are the desktops' own colours.
- **More than the basics.** There are styles for tool bars, status bars, panes, message bars, badges and destructive
  buttons, and a docked pane in a package of its own.

It leans towards the classic desktop on purpose. For an exact copy of WinUI or libadwaita, look elsewhere.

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
- **Sidebars:** `TreeView.sidebar` has no frame and rows from edge to edge, with the header as wide as the row, so a `Grid`
  in it can put a state at the end. A `Button.rowAction` there shows while its row is selected or under the pointer.
- **Document tabs:** `TabStrip.documents` holds an icon, a title that is cut short, a state and an empty `Button.tabClose`,
  which shows on the selected tab and the one under the pointer. Closing, moving and renaming are up to your app.
- **Icons:** `<windsock:Icon IconName="document-open" />` draws an outline in the text colour, by its freedesktop name.
  `Icon.Names` lists them. There are shapes for states too, such as `state-working`; the classes `success`, `warning`,
  `error`, `info` and `secondary` colour them.
- **A theme setting:** `ThemeManager.Use(ThemeStyle, ThemeMode)`.
- **Brushes of your own:** recolour them from `ThemeManager.Current` on `ThemeManager.Changed`. Controls that draw
  with them can derive from `ThemedControl`.
- **Mica on Windows 11:** `WindowBackdrop.Attach(window)`, with `UiChromeBrush` as the window's background.

`dotnet run --project samples/Gallery` shows the controls.
`dotnet run --project samples/Screenshots -- docs` draws the pictures above again.

## Releases

The major version is Avalonia's. Pushing a tag such as `v12.0.0` publishes the packages with that version; see
`.github/workflows/publish.yml` for the one-time setup.

## License

MIT
