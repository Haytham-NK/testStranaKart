# testStranaKart

REST API для работы с терминалами (офисами доставки).

## Описание

Приложение загружает данные о терминалах из JSON-файла (`files/terminals.json`) и сохраняет их в PostgreSQL.

Реализовано:
- автоматическое обновление данных через BackgroundService
- поиск офисов по городу и региону
- получение `CityCode` по названию города

Импорт выполняется:
- ежедневно в 02:00 по МСК
- либо в тестовом режиме (каждую минуту)

## Стек технологий

- C# / .NET 9
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Npgsql (COPY bulk insert)
- Swagger

---

## Конфигурация

Файл `appsettings.json`:

```json
"ImportSettings": {
  "UseTestMode": false,
  "TestIntervalSeconds": 60,
  "DailyRunHourMsk": 2
}
```

- `UseTestMode = true` — импорт каждые N секунд
- `UseTestMode = false` — импорт ежедневно в 02:00 МСК

## Запуск проекта

### 1. Настроить PostgreSQL

Указать строку подключения в `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=terminals;Username=postgres;Password=postgres"
}
```

### 2. Применить миграции

```
dotnet ef database update
```

### 3. Запустить приложение

```
dotnet run
```

### 4. Swagger

После запуска:

https://localhost:xxxx/swagger


## API

### Получить список офисов

GET /api/Offices?cityName=Москва&regionName=Московская


### Получить код города

GET /api/Offices/city-code?cityName=Москва&regionName=Московская


### Ручной запуск импорта

POST /api/Import/offices
