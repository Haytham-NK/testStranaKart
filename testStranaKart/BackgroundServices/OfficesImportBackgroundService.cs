using testStranaKart.Interfaces;

namespace testStranaKart.BackgroundServices
{
    public class OfficesImportBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<OfficesImportBackgroundService> _logger;
        private readonly IConfiguration _configuration;

        public OfficesImportBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<OfficesImportBackgroundService> logger,
            IConfiguration configuration)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("OfficesImportBackgroundService запущен");

            var useTestMode = _configuration.GetValue<bool>("ImportSettings:UseTestMode");
            var testIntervalSeconds = _configuration.GetValue<int>("ImportSettings:TestIntervalSeconds");
            var dailyHour = _configuration.GetValue<int>("ImportSettings:DailyRunHourMsk");

            try
            {
                if (useTestMode)
                {
                    _logger.LogInformation(
                        "Запуск в тестовом режиме. Интервал: {IntervalSeconds} сек.",
                        testIntervalSeconds);

                    while (!stoppingToken.IsCancellationRequested)
                    {
                        await RunImport(stoppingToken);
                        await Task.Delay(TimeSpan.FromSeconds(testIntervalSeconds), stoppingToken);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "Запуск в прод режиме. Ежедневный импорт в {Hour}:00 MSK",
                        dailyHour);

                    while (!stoppingToken.IsCancellationRequested)
                    {
                        var delay = GetDelayUntilNextRun(dailyHour);
                        var nextRunUtc = DateTime.UtcNow.Add(delay);

                        _logger.LogInformation(
                            "Следующий импорт запланирован через {Delay}. UTC time: {NextRunUtc}",
                            delay,
                            nextRunUtc);

                        await Task.Delay(delay, stoppingToken);
                        await RunImport(stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("OfficesImportBackgroundService остановлен");
            }
        }

        private async Task RunImport(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var importService = scope.ServiceProvider.GetRequiredService<IOfficeImportService>();

                _logger.LogInformation("Запуск импорта офисов");
                await importService.ImportAsync(stoppingToken);
                _logger.LogInformation("Импорт офисов завершён");
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Импорт был отменён");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при импорте офисов");
            }
        }

        private static TimeSpan GetDelayUntilNextRun(int hourMsk)
        {
            var moscowTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "Russian Standard Time" : "Europe/Moscow");

            var nowUtc = DateTime.UtcNow;
            var nowMoscow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, moscowTimeZone);

            var nextRunMoscow = nowMoscow.Date.AddHours(hourMsk);

            if (nowMoscow >= nextRunMoscow)
            {
                nextRunMoscow = nextRunMoscow.AddDays(1);
            }

            var nextRunUtc = TimeZoneInfo.ConvertTimeToUtc(nextRunMoscow, moscowTimeZone);

            return nextRunUtc - nowUtc;
        }
    }
}