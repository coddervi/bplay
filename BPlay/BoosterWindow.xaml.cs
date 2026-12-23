using System.Windows;
using BPlay.Services;

namespace BPlay;

public partial class BoosterWindow : Window
{
    private readonly Store store = new();

    public BoosterWindow()
    {
        InitializeComponent();
        EnableBoosterCheck.IsChecked = store.Get("BoosterEnabled") == "true";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        store.Set("BoosterEnabled", EnableBoosterCheck.IsChecked == true ? "true" : "false");
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}