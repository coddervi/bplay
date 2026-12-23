using System.Windows;

namespace BPlay;

public partial class PlusWindow : Window
{
    public PlusWindow() { InitializeComponent(); }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}