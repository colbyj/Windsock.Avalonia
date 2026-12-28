using Avalonia.Controls;
using Windsock;

namespace Gallery;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        LookBox.ItemsSource = Enum.GetValues<ThemeStyle>();
        ModeBox.ItemsSource = Enum.GetValues<ThemeMode>();
        (LookBox.SelectedItem, ModeBox.SelectedItem) = (ThemeStyle.Automatic, ThemeMode.Automatic);
        LookBox.SelectionChanged += (_, _) => Use();
        ModeBox.SelectionChanged += (_, _) => Use();
    }

    private void Use() => ThemeManager.Use((ThemeStyle)LookBox.SelectedItem!, (ThemeMode)ModeBox.SelectedItem!);
}
