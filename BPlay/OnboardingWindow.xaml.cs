using System.Windows;
namespace BPlay;
public partial class OnboardingWindow:Window{
 int page=0;
 readonly (string title,string body)[] pages=[
 ("Добро пожаловать в BPlay","Твоя игровая библиотека в одном месте. Запускай игры и следи за временем."),
 ("Подключи Steam","Войди через официальную страницу Steam Community. Пароль остаётся на стороне Steam. Для импорта нужен открытый профиль игр; API-ключ не требуется."),
 ("Discord Rich Presence","BPlay сможет показывать текущую игру в Discord. Для публикации статуса нужен зарегистрированный Discord Application ID, который будет встроен в приложение — вводить ключи в лаунчере не придётся."),
 ("Учёт игрового времени","BPlay считает время для игр, запущенных через лаунчер."),
 ("Добавь свои игры","Добавляй локальные EXE-файлы и запускай их из общей библиотеки."),
 ("Всё готово!","Настройка завершена. Можно подключить Steam и Discord позже.")];
 public OnboardingWindow(Services.Store s){InitializeComponent();Render();}
 void Render(){var p=pages[page];StepTitle.Text=p.title;StepBody.Text=p.body;Counter.Text=(page+1)+" / 6";BackButton.IsEnabled=page>0;NextButton.Content=page==5?"Начать":"Далее";}
 void Back_Click(object s,RoutedEventArgs e){if(page>0){page--;Render();}}
 void Next_Click(object s,RoutedEventArgs e){if(page==5){DialogResult=true;Close();return;}page++;Render();}
}