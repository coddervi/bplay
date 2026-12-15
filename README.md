# BPlay

Игровой лаунчер для Windows 10/11 x64 на .NET 8.

- Steam OpenID login через официальный сайт Steam Community.
- Импорт библиотеки через Steam Web API с AES-GCM-зашифрованным ключом, который расшифровывается приложением во время работы.
- Добавление и запуск локальных EXE-файлов.
- Учёт времени игр, запущенных через BPlay.
- Discord Rich Presence через Discord RPC.
- Onboarding из шести экранов.
- Portable single-file EXE через GitHub Actions.

## Получить EXE
Открой вкладку Actions, выбери последний успешный запуск Build BPlay и скачай artifact BPlay-Windows-x64.

## Steam
Вход выполняется через Steam OpenID. Для импорта игр используется Steam Web API. Ключ хранится в проекте в зашифрованном AES-GCM виде и расшифровывается внутри приложения во время работы. Это тестовая обфускация, а не полноценная защита: поскольку ключ и дешифровщик находятся в клиентском EXE, технически их можно извлечь. Для публичного релиза используй серверный прокси и новый ключ.

## Discord
Для пользовательского Rich Presence Discord требует Application ID зарегистрированного приложения. Это публичный идентификатор, не секретный API-ключ. Его нужно один раз встроить в релиз BPlay; вводить его пользователю при первом запуске не нужно. Пока Application ID BPlay не настроен, Discord Rich Presence не активируется.

## Сборка
`dotnet publish BPlay/BPlay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish`

Учёт времени относится к играм, запущенным через BPlay.