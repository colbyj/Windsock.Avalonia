using Avalonia.Controls;

namespace Screenshots;

public sealed partial class SampleWindow : Window
{
    public SampleWindow()
    {
        InitializeComponent();
        Table.ItemsSource = new Survey[]
        {
            new("North channel", "Soundings", "Mara", "12 March"), new("Old lighthouse", "Lamp service", "Tobias", "14 March"),
            new("Dry dock", "Inspection", "Mara", "15 March"), new("Mooring field", "Buoy count", "Ines", "18 March"),
            new("South pier", "Repairs", "Tobias", "21 March"),
        };
        Table.SelectedIndex = 1;
        Opened += (_, _) => Table.ContainerFromIndex(1)?.Focus();
    }
}

/// <summary>A row of the table.</summary>
public sealed record Survey(string Place, string Work, string By, string Due);
