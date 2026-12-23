using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using BPlay.Models;
using BPlay.Services;

namespace BPlay;

public partial class MainWindow : Window
{
    private readonly Store store = new();
    private readonly SteamService steam = new();
    private readonly System.Windows.Threading.DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private Game? active;
    private DateTime started;

    private static readonly (string Tag, string Title, string Body)[] Stories =
    [
        ("ОБНОВЛЕНИЕ · BPLAY 2.0", "Новый BPlay", "Обновлённый интерфейс, аккуратные карточки игр, мягкие скругления и более удобная навигация."),
        ("STEAM · АВТОМАТИЗАЦИЯ", "Библиотека сама обновляется", "При запуске BPlay находит установленные игры Steam по локальным файлам. Авторизация и Steam Web API не нужны."),
        ("ДИЗАЙН · УДОБСТВО", "Меньше лишнего", "Кнопки получили скруглённую форму, новые состояния наведения и нажатия. Карточки игр стали чище и просторнее."),
        ("ДАЛЬШЕ · ROADMAP", "Обновления впереди", "Здесь будут появляться новые функции и заметки о следующих версиях BPlay.")
    ];

    public MainWindow()
    {
        InitializeComponent();
        Loaded += Main_Loaded;
        Closed += (_, _) => SaveSession();
        timer.Tick += (_, _) => { if (active != null) StatusText.Text = "Сейчас играет: " + active.Name; };
    }

    private async void Main_Loaded(object sender, RoutedEventArgs e)
    {
        if (store.Get("OnboardingCompleted") != "true")
        {
            var onboarding = new OnboardingWindow(store) { Owner = this };
            if (onboarding.ShowDialog() == true) store.Set("OnboardingCompleted", "true");
        }

        Refresh();
        UpdatePlusStatus();
        await RefreshSteamLibraryAsync();
        _ = CheckForUpdatesAsync(false);
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) => await CheckForUpdatesAsync(true);

    private void Profile_Click(object sender, RoutedEventArgs e)
    {
        var profile = new ProfileWindow(store) { Owner = this };
        profile.ShowDialog();
        string name = store.Get("BPlayProfileName", Environment.UserName);
        StatusText.Text = $"BPLAY ID · {name}";
    }

    private async Task CheckForUpdatesAsync(bool showNoUpdate)
    {
        try
        {
            var service = new UpdateService();
            var release = await service.CheckAsync();
            if (release == null)
            {
                if (showNoUpdate) MessageBox.Show("В репозитории пока нет опубликованных GitHub Releases. Как только выйдет релиз с номером версии и файлами, BPlay сможет его обнаружить.", "BPlay · Обновления", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(2, 0, 0);
            if (release.Version <= current)
            {
                if (showNoUpdate) MessageBox.Show($"У тебя установлена последняя версия BPlay {current}.", "BPlay · Обновления", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string notes = string.IsNullOrWhiteSpace(release.Notes) ? "Описание изменений в этом релизе не добавлено." : release.Notes.Trim();
            if (notes.Length > 2400) notes = notes[..2400] + "\n…";
            string prompt = $"Доступна новая версия BPlay!\n\nУстановлена: {current}\nНовая версия: {release.Tag}\n\nЧто нового:\n{notes}\n\nСкачать обновление сейчас?";
            if (MessageBox.Show(prompt, "BPlay · Доступно обновление", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;

            if (release.Assets.Count == 0)
            {
                Process.Start(new ProcessStartInfo(release.HtmlUrl) { UseShellExecute = true });
                return;
            }

            StatusText.Text = $"Скачиваем BPlay {release.Tag}…";
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "BPlay Updates");
            string file = await service.DownloadAsync(release, downloads);
            UpdateService.OpenDownloadedFile(file);
            StatusText.Text = $"Обновление {release.Tag} скачано";
            MessageBox.Show($"Файл обновления скачан:\n{file}\n\nЕсли это ZIP-архив, распакуй его и замени файлы BPlay после закрытия приложения.", "BPlay · Загрузка завершена", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            if (showNoUpdate) MessageBox.Show("Не удалось проверить или скачать обновление.\n" + ex.Message, "BPlay · Обновления", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Story_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not string indexText || !int.TryParse(indexText, out int index)) return;
        ShowStory(index);
    }

    private void ShowStory(int initialIndex)
    {
        int index = Math.Clamp(initialIndex, 0, Stories.Length - 1);
        var viewer = new Window
        {
            Title = "BPlay · Новости",
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 560,
            Height = 410,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent
        };

        var shell = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(28, 29, 42)),
            CornerRadius = new CornerRadius(22),
            Padding = new Thickness(28),
            BorderBrush = new SolidColorBrush(Color.FromRgb(65, 61, 91)),
            BorderThickness = new Thickness(1)
        };
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var top = new Grid { Margin = new Thickness(0, 0, 0, 22) };
        var progress = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < Stories.Length; i++)
            progress.Children.Add(new Border
            {
                Width = 112, Height = 4, CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 0, 6, 0),
                Background = new SolidColorBrush(i <= index ? Color.FromRgb(177, 154, 255) : Color.FromRgb(67, 68, 84))
            });
        Grid.SetColumn(progress, 0);
        top.Children.Add(progress);
        var close = new Button { Content = "✕", Width = 34, Height = 34, Padding = new Thickness(0), Margin = new Thickness(0), Background = new SolidColorBrush(Color.FromRgb(48, 49, 64)), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => viewer.Close();
        Grid.SetColumn(close, 1);
        top.ColumnDefinitions.Add(new ColumnDefinition());
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.Children.Add(close);
        Grid.SetRow(top, 0);
        layout.Children.Add(top);

        var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 18) };
        var eyebrow = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(182, 163, 255)), FontSize = 11, FontWeight = FontWeights.SemiBold };
        var title = new TextBlock { Foreground = Brushes.White, FontSize = 32, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 15, 0, 12) };
        var body = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(194, 195, 207)), FontSize = 15, TextWrapping = TextWrapping.Wrap, LineHeight = 24 };
        content.Children.Add(eyebrow);
        content.Children.Add(title);
        content.Children.Add(body);
        Grid.SetRow(content, 1);
        layout.Children.Add(content);

        var bottom = new Grid();
        bottom.ColumnDefinitions.Add(new ColumnDefinition());
        bottom.ColumnDefinitions.Add(new ColumnDefinition());
        var previous = new Button { Content = "←  Назад", HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(Color.FromRgb(48, 49, 64)), MinWidth = 110 };
        var next = new Button { Content = "Далее  →", HorizontalAlignment = HorizontalAlignment.Right, Background = new SolidColorBrush(Color.FromRgb(111, 83, 213)), MinWidth = 110 };
        previous.Click += (_, _) => { if (index > 0) { index--; Render(); } };
        next.Click += (_, _) => { if (index < Stories.Length - 1) { index++; Render(); } else viewer.Close(); };
        bottom.Children.Add(previous);
        Grid.SetColumn(next, 1);
        bottom.Children.Add(next);
        Grid.SetRow(bottom, 2);
        layout.Children.Add(bottom);

        void Render()
        {
            eyebrow.Text = Stories[index].Tag;
            title.Text = Stories[index].Title;
            body.Text = Stories[index].Body;
            previous.IsEnabled = index > 0;
            next.Content = index == Stories.Length - 1 ? "Закрыть" : "Далее  →";
            for (int i = 0; i < progress.Children.Count; i++)
                ((Border)progress.Children[i]).Background = new SolidColorBrush(i <= index ? Color.FromRgb(177, 154, 255) : Color.FromRgb(67, 68, 84));
        }

        Render();
        shell.Child = layout;
        viewer.Content = shell;
        viewer.ShowDialog();
    }


    private void WindowDrag(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        Refresh();
        StatusText.Text = "Вся твоя коллекция игр";
    }

    private void GameImage_Failed(object sender, ExceptionRoutedEventArgs e)
    {
        if (sender is not Image image) return;
        if (image.Tag is not true && image.DataContext is Game game && !string.IsNullOrWhiteSpace(game.HeroImageUrl))
        {
            try
            {
                image.Tag = true;
                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(game.HeroImageUrl, UriKind.Absolute);
                bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache;
                bitmap.EndInit();
                image.Source = bitmap;
                return;
            }
            catch { }
        }
        image.Source = null;
        if (image.Parent is Grid grid && grid.Children.Count > 1)
            grid.Children[1].Visibility = Visibility.Visible;
    }

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is Game game)
        {
            var details = new GameDetailsWindow(game) { Owner = this };
            details.ShowDialog();
        }
    }

    private void Refresh()
    {
        GamesList.ItemsSource = null;
        GamesList.ItemsSource = store.Games.ToList();
        if (GameCountText != null) GameCountText.Text = $"{store.Games.Count} ИГР";
    }

    private void UpdatePlusStatus()
    {
        bool activePlus = store.Get("PlusActive") == "true";
        PlusStatusText.Text = activePlus ? "BPLAY PLUS · Активна" : "BPLAY PLUS · Не активна";
    }

    private void AddGame_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Программы (*.exe)|*.exe", Title = "Выбери игру" };
        if (dialog.ShowDialog() == true)
        {
            store.Games.Add(new Game { Name = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName), ExePath = dialog.FileName, InstallDirectory = Path.GetDirectoryName(dialog.FileName), Source = "Добавлена вручную", Description = "Локальная игра, добавленная в библиотеку BPlay." });
            store.SaveGames();
            Refresh();
        }
    }

    private async void Steam_Click(object sender, RoutedEventArgs e) => await RefreshSteamLibraryAsync();

    private async Task RefreshSteamLibraryAsync()
    {
        try
        {
            StatusText.Text = "Импортируем установленные игры в библиотеку BPlay…";
            var games = await steam.ScanInstalledGamesAsync();
            await steam.EnrichMetadataAsync(games);
            foreach (var game in games)
            {
                var existing = store.Games.FirstOrDefault(x => x.SteamAppId == game.SteamAppId);
                if (existing == null) store.Games.Add(game);
                else
                {
                    existing.Name = game.Name;
                    existing.ImageUrl = game.ImageUrl;
                    existing.Description = game.Description;
                    existing.ExePath = game.ExePath;\n                    existing.InstallDirectory = game.InstallDirectory;\n                    existing.Source = game.Source;\n                    existing.HeroImageUrl = game.HeroImageUrl;\n                    existing.Developer = game.Developer;\n                    existing.Publisher = game.Publisher;\n                    existing.Genre = game.Genre;\n                    existing.ReleaseDate = game.ReleaseDate;\n                    existing.StoreUrl = game.StoreUrl;
                }
            }

            store.SaveGames();
            Refresh();
            StatusText.Text = games.Count == 0 ? "Игры не найдены. Добавь игру вручную или проверь папки установки." : $"В BPlay импортировано игр: {games.Count}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось прочитать локальную библиотеку Steam";
            MessageBox.Show("Не удалось просканировать файлы Steam.\n" + ex.Message, "BPlay", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Booster_Click(object sender, RoutedEventArgs e)
    {
        if (store.Get("PlusActive") != "true")
        {
            MessageBox.Show("BPlay Booster входит в BPLAY PLUS. Открой раздел BPLAY PLUS, чтобы узнать о подписке.", "BPlay Booster", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var window = new BoosterWindow { Owner = this };
        window.ShowDialog();
    }

    private void Plus_Click(object sender, RoutedEventArgs e)
    {
        var window = new PlusWindow { Owner = this };
        window.ShowDialog();
        UpdatePlusStatus();
    }

    private void Launch_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not Game game) return;
        SaveSession();
        try
        {
            if (!string.IsNullOrWhiteSpace(game.ExePath) && File.Exists(game.ExePath))
            {
                var process = Process.Start(new ProcessStartInfo(game.ExePath)
                {
                    WorkingDirectory = game.InstallDirectory ?? Path.GetDirectoryName(game.ExePath) ?? Environment.CurrentDirectory,
                    UseShellExecute = true
                });
                if (process != null && store.Get("PlusActive") == "true" && store.Get("BoosterEnabled") == "true")
                {
                    try { process.PriorityClass = ProcessPriorityClass.AboveNormal; } catch { }
                }
            }
            else if (game.SteamAppId.HasValue)
            {
                Process.Start(new ProcessStartInfo("steam://run/" + game.SteamAppId.Value) { UseShellExecute = true });
            }
            else
            {
                MessageBox.Show("Исполняемый файл игры не найден. Удали запись и добавь правильный EXE через «Добавить игру».", "BPlay", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            active = game;
            started = DateTime.Now;
            timer.Start();
            StatusText.Text = "Запущено: " + game.Name;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    private void SaveSession()
    {
        if (active == null) return;
        active.TotalSeconds += Math.Max(0, (long)(DateTime.Now - started).TotalSeconds);
        active.LastPlayed = DateTime.Now;
        active = null;
        timer.Stop();
        store.SaveGames();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is Game game)
        {
            if (active == game) SaveSession();
            store.Games.Remove(game);
            store.SaveGames();
            Refresh();
        }
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (GamesList == null || SearchBox == null) return;
        string query = SearchBox.Text;
        var filtered = store.Games.Where(g =>
            g.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (g.Developer?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (g.Publisher?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        GamesList.ItemsSource = filtered;
        if (GameCountText != null) GameCountText.Text = $"{filtered.Count} ИГР";
    }

} ИГР";
    }
}