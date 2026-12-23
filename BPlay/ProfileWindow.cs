using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BPlay.Services;

namespace BPlay;

public sealed class ProfileWindow : Window
{
    private readonly Store store;
    private readonly TextBox nameBox;
    private readonly TextBlock codeText;

    public ProfileWindow(Store store)
    {
        this.store = store;
        Title = "BPLAY ID";
        Width = 520;
        Height = 470;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(16, 17, 22));
        Foreground = Brushes.White;

        string deviceCode = store.Get("BPlayDeviceCode");
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            deviceCode = CreateDeviceCode();
            store.Set("BPlayDeviceCode", deviceCode);
        }

        var root = new StackPanel { Margin = new Thickness(30) };
        root.Children.Add(new TextBlock { Text = "BPLAY ID", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(182, 163, 255)) });
        root.Children.Add(new TextBlock { Text = "Твой игровой профиль", FontSize = 27, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 8) });
        root.Children.Add(new TextBlock { Text = "Профиль хранится локально на этом компьютере. Никаких аккаунтов, серверов или передачи данных.", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(169, 171, 185)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 22) });

        root.Children.Add(new TextBlock { Text = "ИМЯ ПРОФИЛЯ", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(145, 147, 163)) });
        nameBox = new TextBox { Text = store.Get("BPlayProfileName", Environment.UserName), FontSize = 16, Padding = new Thickness(10), Margin = new Thickness(0, 7, 0, 20) };
        root.Children.Add(nameBox);

        root.Children.Add(new TextBlock { Text = "ТВОЙ ИНДИВИДУАЛЬНЫЙ КОД УСТРОЙСТВА", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(145, 147, 163)) });
        codeText = new TextBlock { Text = deviceCode, FontSize = 19, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(198, 184, 255)), Margin = new Thickness(0, 10, 0, 8) };
        root.Children.Add(codeText);
        var copy = new Button { Content = "Скопировать код", Padding = new Thickness(12, 8, 12, 8), HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(Color.FromRgb(48, 45, 68)) };
        copy.Click += (_, _) => { Clipboard.SetText(deviceCode); MessageBox.Show(this, "Код устройства скопирован.", "BPLAY ID", MessageBoxButton.OK, MessageBoxImage.Information); };
        root.Children.Add(copy);

        root.Children.Add(new TextBlock { Text = "Важно: код — это идентификатор устройства, а не пароль. Он не переносит профиль на другой ПК и не восстанавливает данные после удаления локальных файлов.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(147, 149, 163)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 18, 0, 20) });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = "Сохранить профиль", Padding = new Thickness(15, 9, 15, 9), Background = new SolidColorBrush(Color.FromRgb(118, 87, 246)) };
        save.Click += (_, _) =>
        {
            string name = nameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) { MessageBox.Show(this, "Введи имя профиля.", "BPLAY ID", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            store.Set("BPlayProfileName", name);
            DialogResult = true;
            Close();
        };
        buttons.Children.Add(save);
        root.Children.Add(buttons);
        Content = root;
    }

    private static string CreateDeviceCode()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        byte[] bytes = RandomNumberGenerator.GetBytes(12);
        string raw = string.Concat(bytes.Select(b => alphabet[b % alphabet.Length]));
        return $"BPLAY-{raw[..4]}-{raw[4..8]}-{raw[8..12]}";
    }
}
