using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using BPlay.Models;

namespace BPlay;

public sealed class GameDetailsWindow : Window
{
    private readonly Game game;

    public GameDetailsWindow(Game game)
    {
        this.game = game;
        Title = game.Name + " · BPlay";
        Width = 900;
        Height = 650;
        MinWidth = 720;
        MinHeight = 540;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        Background = Brushes.Transparent;
        AllowsTransparency = true;

        var shell = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 18, 27)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(48, 50, 67)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            ClipToBounds = true
        };
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var titlebar = new Border { Background = new SolidColorBrush(Color.FromRgb(22, 24, 35)), Padding = new Thickness(18, 0, 12, 0) };
        titlebar.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        var titleRow = new Grid();
        titleRow.Children.Add(new TextBlock { Text = "BPLAY  /  GAME DETAILS", Foreground = new SolidColorBrush(Color.FromRgb(182, 163, 255)), FontWeight = FontWeights.Bold, FontSize = 11, VerticalAlignment = VerticalAlignment.Center });
        var close = MakeButton("×", "#303241");
        close.Width = 36; close.Height = 30; close.HorizontalAlignment = HorizontalAlignment.Right;
        close.Click += (_, _) => Close();
        titleRow.Children.Add(close);
        titlebar.Child = titleRow;
        Grid.SetRow(titlebar, 0);
        root.Children.Add(titlebar);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var body = new StackPanel { Margin = new Thickness(26) };
        var hero = new Grid { Height = 245, ClipToBounds = true };
        hero.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(39, 39, 59)), CornerRadius = new CornerRadius(14) });
        if (TryImage(game.HeroImageUrl ?? game.ImageUrl) is ImageSource image)
            hero.Children.Add(new Image { Source = image, Stretch = Stretch.UniformToFill, Opacity = 0.92 });
        var shade = new Border { CornerRadius = new CornerRadius(14), Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(230, 8, 9, 14), 90) };
        hero.Children.Add(shade);
        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(22) };
        title.Children.Add(new TextBlock { Text = game.Name, FontSize = 30, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap });
        title.Children.Add(new TextBlock { Text = game.Source ?? "Локальная игра", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(202, 190, 255)), Margin = new Thickness(0, 6, 0, 0) });
        hero.Children.Add(title);
        body.Children.Add(hero);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 18) };
        var play = MakeButton("▶   Играть", "#7657F6");
        play.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(game.ExePath) && System.IO.File.Exists(game.ExePath))
                Process.Start(new ProcessStartInfo(game.ExePath) { WorkingDirectory = game.InstallDirectory ?? System.IO.Path.GetDirectoryName(game.ExePath) ?? Environment.CurrentDirectory, UseShellExecute = true });
            else if (game.SteamAppId.HasValue)
                Process.Start(new ProcessStartInfo("steam://run/" + game.SteamAppId.Value) { UseShellExecute = true });
            else
                MessageBox.Show("Не найден EXE этой игры.", "BPlay", MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        actions.Children.Add(play);
        if (!string.IsNullOrWhiteSpace(game.StoreUrl))
        {
            var store = MakeButton("Открыть страницу игры  ↗", "#292C3B");
            store.Margin = new Thickness(10, 0, 0, 0);
            store.Click += (_, _) => Process.Start(new ProcessStartInfo(game.StoreUrl) { UseShellExecute = true });
            actions.Children.Add(store);
        }
        body.Children.Add(actions);

        body.Children.Add(Section("ОБ ИГРЕ"));
        body.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(game.Description) ? "Описание для этой игры пока недоступно." : game.Description,
            Foreground = new SolidColorBrush(Color.FromRgb(194, 196, 209)),
            FontSize = 14, TextWrapping = TextWrapping.Wrap, LineHeight = 22,
            Margin = new Thickness(0, 8, 0, 20)
        });

        body.Children.Add(Section("ИНФОРМАЦИЯ"));
        var info = new Grid { Margin = new Thickness(0, 10, 0, 18) };
        info.ColumnDefinitions.Add(new ColumnDefinition());
        info.ColumnDefinitions.Add(new ColumnDefinition());
        AddInfo(info, 0, 0, "РАЗРАБОТЧИК", game.Developer);
        AddInfo(info, 1, 0, "ИЗДАТЕЛЬ", game.Publisher);
        AddInfo(info, 0, 1, "ЖАНРЫ", game.Genre);
        AddInfo(info, 1, 1, "ДАТА ВЫХОДА", game.ReleaseDate);
        AddInfo(info, 0, 2, "ВРЕМЯ В ИГРЕ", game.PlaytimeText);
        AddInfo(info, 1, 2, "ПОСЛЕДНИЙ ЗАПУСК", game.LastPlayedText);
        AddInfo(info, 0, 3, "ИСТОЧНИК", game.Source);
        AddInfo(info, 1, 3, "СТАТУС", game.IsInstalled ? "Установлена" : "Не установлена");
        body.Children.Add(info);

        body.Children.Add(Section("РАСПОЛОЖЕНИЕ ФАЙЛОВ"));
        body.Children.Add(new TextBlock
        {
            Text = game.InstallDirectory ?? game.ExePath ?? "Путь не определён",
            Foreground = new SolidColorBrush(Color.FromRgb(145, 149, 166)),
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 22)
        });

        scroll.Content = body;
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        shell.Child = root;
        Content = shell;

        Loaded += (_, _) =>
        {
            Opacity = 0;
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            BeginAnimation(OpacityProperty, fade);
        };
    }

    private static Button MakeButton(string text, string background) => new()
    {
        Content = text, Background = (Brush)new BrushConverter().ConvertFromString(background)!,
        Foreground = Brushes.White, BorderThickness = new Thickness(0),
        Padding = new Thickness(16, 10, 16, 10), FontWeight = FontWeights.SemiBold,
        Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left
    };

    private static TextBlock Section(string text) => new()
    {
        Text = text, Foreground = new SolidColorBrush(Color.FromRgb(142, 145, 165)),
        FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 0)
    };

    private static void AddInfo(Grid grid, int column, int row, string label, string? value)
    {
        while (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var stack = new StackPanel { Margin = new Thickness(0, 0, 16, 16) };
        stack.Children.Add(new TextBlock { Text = label, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(126, 130, 149)) });
        stack.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(value) ? "Нет данных" : value, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(230, 231, 238)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        Grid.SetColumn(stack, column); Grid.SetRow(stack, row); grid.Children.Add(stack);
    }

    private static ImageSource? TryImage(string? url)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(url, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch { return null; }
    }
}