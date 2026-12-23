using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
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
        if (!string.IsNullOrWhiteSpace(store.Get("SteamId")))
            await EnrichMissingMetadataAsync();
    }

    private void Refresh()
    {
        GamesList.ItemsSource = null;
        GamesList.ItemsSource = store.Games.ToList();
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
            store.Games.Add(new Game { Name = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName), ExePath = dialog.FileName });
            store.SaveGames();
            Refresh();
        }
    }

    private async void Steam_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Ожидание входа в Steam…";
            string? id = await steam.LoginAsync();
            if (id == null) { MessageBox.Show("Steam не подтвердил вход."); return; }
            store.Set("SteamId", id);
            var games = await steam.GetGamesAsync(id);
            foreach (var game in games)
            {
                var existing = store.Games.FirstOrDefault(x => x.SteamAppId == game.SteamAppId);
                if (existing == null) store.Games.Add(game);
                else { existing.Name = game.Name; existing.TotalSeconds = game.TotalSeconds; }
            }
            StatusText.Text = "Загружаем обложки и описания Steam…";
            await steam.EnrichGamesAsync(store.Games);
            store.SaveGames();
            Refresh();
            StatusText.Text = "Steam подключён · импортировано игр: " + games.Count;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось импортировать библиотеку. Проверь, что список игр в Steam открыт для просмотра.\n" + ex.Message);
            StatusText.Text = "Не удалось подключиться к Steam";
        }
    }

    private async Task EnrichMissingMetadataAsync()
    {
        try
        {
            await steam.EnrichGamesAsync(store.Games);
            store.SaveGames();
            Refresh();
        }
        catch { }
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
            if (game.SteamAppId.HasValue)
                Process.Start(new ProcessStartInfo("steam://run/" + game.SteamAppId.Value) { UseShellExecute = true });
            else if (!string.IsNullOrWhiteSpace(game.ExePath) && File.Exists(game.ExePath))
            {
                var process = Process.Start(new ProcessStartInfo(game.ExePath) { UseShellExecute = true });
                if (process != null && store.Get("PlusActive") == "true" && store.Get("BoosterEnabled") == "true")
                {
                    try { process.PriorityClass = ProcessPriorityClass.AboveNormal; } catch { }
                }
            }
            else { MessageBox.Show("Путь к EXE не найден."); return; }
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
        GamesList.ItemsSource = store.Games.Where(g => g.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}