# BPlay

Игровой лаунчер для Windows 10/11 x64 на .NET 8.

- Steam OpenID login через официальный сайт Steam Community.
- Импорт библиотеки из публичного Steam-профиля через XML endpoint — без Steam Web API key. Профиль и список игр должны быть публичными.
- Добавление и запуск локальных EXE-файлов.
- Учёт времени игр, запущенных через BPlay.
- Discord Rich Presence через Discord RPC.
- Onboarding из шести экранов.
- Portable single-file EXE через GitHub Actions.

## Получить EXE
Открой вкладку Actions, выбери последний успешный запуск Build BPlay и скачай artifact BPlay-Windows-x64.

## Discord
Для пользовательского Rich Presence Discord требует Application ID зарегистрированного приложения. Это публичный идентификатор, не секретный API-ключ. Его нужно один раз встроить в релиз BPlay; вводить его пользователю при первом запуске не нужно. Пока Application ID BPlay не настроен, Discord Rich Presence не активируется.

## Steam
Вход через Steam OpenID. Импорт библиотеки работает для публичных профилей без API key. Если игры скрыты настройками приватности Steam, импорт будет недоступен.

## Сборка
`dotnet publish BPlay/BPlay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish`

Учёт времени относится к играм, запущенным через BPlay.