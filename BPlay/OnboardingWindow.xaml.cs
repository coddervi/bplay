using System.Windows;

namespace BPlay;

public partial class OnboardingWindow : Window
{
    private int page;
    private readonly (string title, string body)[] pages =
    [
        ("Добро пожаловать в BPlay", "Твоя игровая библиотека в одном месте. Запускай игры и следи за временем."),
        ("Автоматическая библиотека Steam", "BPlay сам находит установленные игры при запуске, читая локальные манифесты и кэш обложек. Вход в Steam и API-ключ не нужны."),
        ("BPLAY PLUS", "Дополнительные возможности и BPlay Booster. Покупка подписки временно недоступна в вашем регионе."),
        ("Учёт игрового времени", "BPlay считает время для игр, запущенных через лаунчер."),
        ("Добавь свои игры", "Добавляй локальные EXE-файлы и запускай их из общей библиотеки."),
        ("Всё готово!", "Библиотека Steam будет обновляться автоматически при каждом запуске BPlay.")
    ];

    public OnboardingWindow(Services.Store store) { InitializeComponent(); Render(); }

    private void Render()
    {
        var current = pages[page];
        StepTitle.Text = current.title;
        StepBody.Text = current.body;
        Counter.Text = (page + 1) + " / 6";
        BackButton.IsEnabled = page > 0;
        NextButton.Content = page == 5 ? "Начать" : "Далее";
    }

    private void Back_Click(object sender, RoutedEventArgs e) { if (page > 0) { page--; Render(); } }
    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (page == 5) { DialogResult = true; Close(); return; }
        page++;
        Render();
    }
}