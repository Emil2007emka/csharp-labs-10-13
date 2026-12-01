# Лабораторные работы по C# №10–13

Скачайте репозиторий целиком. Можно открыть отдельное решение в Visual Studio или весь репозиторий в Visual Studio Code. Проекты №12 и №13 используют общую папку `ExamData`, поэтому её расположение относительно решений нужно сохранить.

| Работа | Решение | Что используется |
| --- | --- | --- |
| №10. Цены акций | `ConsoleApp10.sln` | .NET 8, Entity Framework Core, SQLite, Market Data |
| №11. TCP и REST API | `ConsoleApp11/ConsoleApp11.sln` | .NET 8, SQLite, ASP.NET Core, PostgreSQL и Docker |
| №12. Учёт результатов ЕГЭ | `ConsoleApp12/ConsoleApp12.sln` | .NET 8, Razor Pages, SQLite |
| №13. Мобильное приложение результатов ЕГЭ | `ConsoleApp13/ConsoleApp13.sln` | .NET 9, .NET MAUI для Android, SQLite |

## ЛР №10

Откройте решение и запустите `ConsoleApp10`. Введите свой токен Market Data. Пункт **1** запрашивает цены по выбранному тикеру и сравнивает две последние сессии. Пункт **2** обрабатывает список из `ticker.txt`. Программа создаёт `stocks.db` рядом с исполняемым файлом, например в `ConsoleApp10/bin/Debug/net8.0`.

## ЛР №11

Для TCP-задания заполните локальную базу в ЛР №10 и скопируйте `stocks.db` в `ConsoleApp11/StockServer/Data`. Создайте папку `Data`, если она ещё отсутствует. Запустите профиль **«ЛР11 — TCP котировки»** и введите в окне клиента тикер, который есть в базе.

Для REST-задания запустите Docker Desktop. В PowerShell из папки `ConsoleApp11` выполните `./Start-Northwind.ps1`. Скрипт загружает исходный набор Northwind и запускает PostgreSQL. После запуска базы выберите профиль **«ЛР11 — REST Northwind»**. Клиент позволяет просматривать список перевозчиков, искать запись по номеру, добавлять, изменять и удалять записи.

## ЛР №12

Запустите `ConsoleApp12`. Сайт откроется по адресу `http://127.0.0.1:5113`. Добавьте участника и предмет, затем внесите результат. База SQLite создаётся при первом запуске.

## ЛР №13

В Visual Studio требуется рабочая нагрузка .NET MAUI с Android SDK. Выберите Android-эмулятор или подключённое Android-устройство и запустите `ConsoleApp13`. Приложение создаёт собственную локальную базу с той же схемой, что в №12.

## Запуск в Visual Studio Code

Откройте корень репозитория через **File → Open Folder**. Для №10–12 потребуется .NET 8 SDK. Запускать проекты можно из терминала VS Code командами ниже.

| Что запустить | Команда из корня репозитория |
| --- | --- |
| №10. Цены акций | `dotnet run --project ConsoleApp10` |
| №11. TCP-сервер | `dotnet run --project ConsoleApp11/StockServer` |
| №11. TCP-клиент | `dotnet run --project ConsoleApp11/StockClient` |
| №11. REST API | `dotnet run --project ConsoleApp11/NorthwindApi` |
| №11. REST-клиент | `dotnet run --project ConsoleApp11/NorthwindClient` |
| №12. Сайт | `dotnet run --project ConsoleApp12` |

Для обоих заданий №11 сервер и клиент запускаются в отдельных терминалах. Сначала подготовьте SQLite или Northwind по инструкции выше, затем запустите сервер и клиент.

Для №13 установите .NET 9 SDK, расширение **.NET MAUI** для VS Code и рабочую нагрузку MAUI для Android. Настройте Android SDK и эмулятор или подключите Android-устройство. Выберите `ConsoleApp13` как запускаемый проект и устройство как цель отладки, затем нажмите **F5**.
