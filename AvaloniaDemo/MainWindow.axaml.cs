using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AvaloniaDemo;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void NewSchedule_Click(object? sender, RoutedEventArgs e)
    {
        Preview.Text = "New schedule";
    }

    private void Open_Click(object? sender, RoutedEventArgs e)
    {
        Preview.Text = "Open";
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        Preview.Text = "Save";
    }
}
