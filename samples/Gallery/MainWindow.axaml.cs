using Avalonia.Controls;
using Avalonia.Layout;
using Windsock;

namespace Gallery;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Table.ItemsSource = new Entry[]
        {
            new("Chart room", "Survey notes", "3.00"), new("Dry dock", "Inspection", "1.25"), new("Harbour survey", "Soundings", "6.50"),
            new("Lighthouse", "Lamp service", "4.00"), new("Mooring plan", "Drawings", "2.00"), new("Signal flags", "Stock count", "5.00"),
            new("Tide tables", "Proofing", "7.00"), new("Tide tables", "Printing", "0.75"),
        };
        Icons.Children.AddRange(Windsock.Icon.Names.Select(name => new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6, Width = 160,
            Children = { new Windsock.Icon { IconName = name }, new TextBlock { Text = name } },
        }));
        LookBox.ItemsSource = Enum.GetValues<ThemeStyle>();
        ModeBox.ItemsSource = Enum.GetValues<ThemeMode>();
        (LookBox.SelectedItem, ModeBox.SelectedItem) = (ThemeStyle.Automatic, ThemeMode.Automatic);
        LookBox.SelectionChanged += (_, _) => Use();
        ModeBox.SelectionChanged += (_, _) => Use();
    }

    private void Use() => ThemeManager.Use((ThemeStyle)LookBox.SelectedItem!, (ThemeMode)ModeBox.SelectedItem!);
}

/// <summary>A row of the table.</summary>
public sealed record Entry(string Project, string Task, string Hours);
