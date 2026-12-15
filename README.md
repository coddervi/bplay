# BPlay

Игровой лаунчер для Windows 10/11 x64 на .NET 8.

- Steam OpenID login через официальный сайт Steam Community с проверкой ответа.
- Импорт библиотеки Steam через Steam Web API (требуется API key; приватные игры могут быть недоступны).
- Добавление и запуск локальных EXE-файлов.
- Учёт времени игр, запущенных через BPlay.
- Discord Rich Presence.
- Onboarding из шести экранов.
- Portable single-file EXE через GitHub Actions.

## Получить EXE
Открой вкладку Actions, выбери последний успешный запуск Build BPlay и скачай artifact BPlay-Windows-x64. Внутри находится BPlay.exe.

## Discord
Создай приложение в Discord Developer Portal, скопируй Application ID и введи его в BPlay. Добавь Rich Presence Art Asset с ключом bplay. Discord Desktop должен быть запущен.

## Steam
Вход идёт через Steam OpenID. Для импорта игр нужен Steam Web API key. Не публикуй ключ в репозитории.

## Локальная сборка
dotnet publish BPlay/BPlay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish

BPlay не отслеживает игры, запущенные независимо от лаунчера.