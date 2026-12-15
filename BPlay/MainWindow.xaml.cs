using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using BPlay.Models;
using BPlay.Services;
namespace BPlay;
public partial class MainWindow:Window {
 const string DiscordApplicationId="1582479728714186896";
 readonly Store store=new(); readonly DiscordService discord=new();
 readonly System.Windows.Threading.DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
 Game? active; DateTime started;
 public MainWindow(){InitializeComponent();Loaded+=Main_Loaded;Closed+=(s,e)=>{SaveSession();discord.Dispose();};timer.Tick+=(s,e)=>{if(active!=null)StatusText.Text="Сейчас играет: "+active.Name;};}
 void Main_Loaded(object s,RoutedEventArgs e){if(store.Get("OnboardingCompleted")!="true"){var w=new OnboardingWindow(store){Owner=this};w.ShowDialog();}store.Set("DiscordAppId",DiscordApplicationId);if(discord.Connect(DiscordApplicationId))discord.SetIdle();Refresh();}
 void Refresh(){GamesList.ItemsSource=null;GamesList.ItemsSource=store.Games;}
 void AddGame_Click(object s,RoutedEventArgs e){var d=new OpenFileDialog{Filter="Программы (*.exe)|*.exe",Title="Выбери игру"};if(d.ShowDialog()==true){store.Games.Add(new Game{Name=System.IO.Path.GetFileNameWithoutExtension(d.FileName),ExePath=d.FileName});store.SaveGames();Refresh();}}
 async void Steam_Click(object s,RoutedEventArgs e){try{StatusText.Text="Ожидание входа в Steam…";var id=await new SteamService().LoginAsync();if(id==null){MessageBox.Show("Steam не подтвердил вход.");return;}store.Set("SteamId",id);var games=await new SteamService().GetGamesAsync(id);foreach(var g in games)if(!store.Games.Any(x=>x.SteamAppId==g.SteamAppId))store.Games.Add(g);store.SaveGames();Refresh();StatusText.Text="Steam подключён · импортировано игр: "+games.Count;}catch(Exception ex){MessageBox.Show("Не удалось импортировать библиотеку. Проверь, что список игр в Steam открыт для просмотра.\n"+ex.Message);}}
 void Discord_Click(object s,RoutedEventArgs e){if(discord.Connect(DiscordApplicationId)){discord.SetIdle();MessageBox.Show("Discord Rich Presence подключён. Запусти игру через BPlay — статус появится в Discord.");}else{MessageBox.Show("Не удалось подключиться к Discord. Убедись, что Discord запущен и ты вошёл в аккаунт.");}}
 void Launch_Click(object s,RoutedEventArgs e){if((s as Button)?.Tag is not Game g)return;SaveSession();try{if(g.SteamAppId.HasValue)Process.Start(new ProcessStartInfo("steam://run/"+g.SteamAppId){UseShellExecute=true});else if(!string.IsNullOrWhiteSpace(g.ExePath)&&File.Exists(g.ExePath))Process.Start(new ProcessStartInfo(g.ExePath){UseShellExecute=true});else{MessageBox.Show("Путь к EXE не найден.");return;}active=g;started=DateTime.Now;timer.Start();discord.SetGame(g.Name);StatusText.Text="Запущено: "+g.Name;}catch(Exception ex){MessageBox.Show(ex.Message);}}
 void SaveSession(){if(active!=null){active.TotalSeconds+=Math.Max(0,(long)(DateTime.Now-started).TotalSeconds);active.LastPlayed=DateTime.Now;active=null;timer.Stop();store.SaveGames();discord.SetIdle();}}
 void Delete_Click(object s,RoutedEventArgs e){if((s as Button)?.Tag is Game g){if(active==g)SaveSession();store.Games.Remove(g);store.SaveGames();Refresh();}}
 void Search_Changed(object s,TextChangedEventArgs e){if(GamesList==null||SearchBox==null)return;string q=SearchBox.Text;GamesList.ItemsSource=store.Games.Where(g=>g.Name.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();}
}