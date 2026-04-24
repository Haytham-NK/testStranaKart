using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using testStranaKart.Data;
using testStranaKart.Dtos.Import;
using testStranaKart.Interfaces;
using testStranaKart.Models;

namespace testStranaKart.Services;

public class OfficeImportService : IOfficeImportService
{
    private readonly DellinDictionaryDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<OfficeImportService> _logger;

    public OfficeImportService(
        DellinDictionaryDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<OfficeImportService> logger)
    {
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_environment.ContentRootPath, "files", "terminals.json");

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Файл импорта не найден: {FilePath}", filePath);
            return;
        }

        var startedAt = DateTime.UtcNow;

        try
        {
            await using var stream = File.OpenRead(filePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var root = await JsonSerializer.DeserializeAsync<RootImportDto>(stream, options, cancellationToken);

            if (root?.Cities is null || root.Cities.Count == 0)
            {
                _logger.LogWarning("В JSON не найдено городов для импорта");
                return;
            }

            var offices = MapToOffices(root);

            _logger.LogInformation("Подготовлено {Count} офисов для импорта", offices.Count);

            await BulkInsertAsync(offices, cancellationToken);

            var duration = DateTime.UtcNow - startedAt;

            _logger.LogInformation(
                "Импорт завершён через COPY. Импортировано {Count} офисов за {Ms} мс",
                offices.Count,
                duration.TotalMilliseconds);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Импорт офисов был отменён");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при импорте офисов");
            throw;
        }
    }

    private async Task BulkInsertAsync(List<Office> offices, CancellationToken cancellationToken)
    {
        await using var conn = (NpgsqlConnection)_dbContext.Database.GetDbConnection();

        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var transaction = await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (var cmd = new NpgsqlCommand(
                """TRUNCATE TABLE "phones", "offices" RESTART IDENTITY CASCADE;""",
                conn, transaction))
            {
                await cmd.ExecuteNonQueryAsync(cancellationToken);

                _logger.LogInformation("Очищены таблицы phones и offices перед импортом");
            }

            await using (var writer = await conn.BeginBinaryImportAsync(
                """
                COPY "offices" (
                    "Id","Code","CityCode","Uuid","Type","CountryCode",
                    "AddressRegion","AddressCity","AddressStreet",
                    "AddressHouseNumber","AddressApartment","WorkTime",
                    "Latitude","Longitude"
                ) FROM STDIN (FORMAT BINARY)
                """, cancellationToken))
            {
                foreach (var o in offices)
                {
                    await writer.StartRowAsync(cancellationToken);

                    await writer.WriteAsync(o.Id, NpgsqlDbType.Integer, cancellationToken);
                    await WriteText(writer, o.Code, cancellationToken);
                    await writer.WriteAsync(o.CityCode, NpgsqlDbType.Integer, cancellationToken);
                    await WriteText(writer, o.Uuid, cancellationToken);

                    if (o.Type.HasValue)
                        await writer.WriteAsync((int)o.Type.Value, NpgsqlDbType.Integer, cancellationToken);
                    else
                        await writer.WriteNullAsync(cancellationToken);

                    await WriteText(writer, o.CountryCode, cancellationToken);
                    await WriteText(writer, o.AddressRegion, cancellationToken);
                    await WriteText(writer, o.AddressCity, cancellationToken);
                    await WriteText(writer, o.AddressStreet, cancellationToken);
                    await WriteText(writer, o.AddressHouseNumber, cancellationToken);
                    await WriteText(writer, o.AddressApartment, cancellationToken);
                    await WriteText(writer, o.WorkTime, cancellationToken);

                    await writer.WriteAsync(o.Coordinates.Latitude, NpgsqlDbType.Double, cancellationToken);
                    await writer.WriteAsync(o.Coordinates.Longitude, NpgsqlDbType.Double, cancellationToken);
                }

                await writer.CompleteAsync(cancellationToken);
            }

            await using (var writer = await conn.BeginBinaryImportAsync(
                """
                COPY "phones" ("Id","OfficeId","PhoneNumber","Additional")
                FROM STDIN (FORMAT BINARY)
                """, cancellationToken))
            {
                foreach (var o in offices)
                {
                    foreach (var p in o.Phones)
                    {
                        await writer.StartRowAsync(cancellationToken);

                        await writer.WriteAsync(p.Id, NpgsqlDbType.Integer, cancellationToken);
                        await writer.WriteAsync(p.OfficeId, NpgsqlDbType.Integer, cancellationToken);
                        await writer.WriteAsync(p.PhoneNumber, NpgsqlDbType.Varchar, cancellationToken);

                        if (string.IsNullOrWhiteSpace(p.Additional))
                            await writer.WriteNullAsync(cancellationToken);
                        else
                            await writer.WriteAsync(p.Additional, NpgsqlDbType.Varchar, cancellationToken);
                    }
                }

                await writer.CompleteAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task WriteText(NpgsqlBinaryImporter writer, string? value, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(value))
            await writer.WriteNullAsync(ct);
        else
            await writer.WriteAsync(value.Trim(), NpgsqlDbType.Varchar, ct);
    }

    private static List<Office> MapToOffices(RootImportDto root)
    {
        var result = new List<Office>();

        foreach (var city in root.Cities)
        {
            if (!city.CityId.HasValue || city.CityId <= 0)
                continue;

            foreach (var t in city.Terminals?.Terminal ?? [])
            {
                if (string.IsNullOrWhiteSpace(t.Id))
                    continue;

                var addressParts = ParseAddressParts(t.Address);

                var office = new Office
                {
                    Code = t.Id.Trim(),
                    CityCode = city.CityId.Value,
                    Uuid = string.IsNullOrWhiteSpace(t.Uid) ? t.Id.Trim() : t.Uid.Trim(),
                    CountryCode = "RU",
                    Type = ResolveType(t),
                    Coordinates = new Coordinates
                    {
                        Latitude = ParseDouble(t.Latitude),
                        Longitude = ParseDouble(t.Longitude)
                    },
                    AddressRegion = AddressParser.ExtractRegion(t.FullAddress),
                    AddressCity = AddressParser.ExtractCity(t.FullAddress, city.Name),
                    AddressStreet = addressParts.Street,
                    AddressHouseNumber = addressParts.HouseNumber,
                    AddressApartment = addressParts.Apartment,
                    WorkTime = FormatWorkTime(t.Worktables)
                };

                AddPhones(office, t);

                result.Add(office);
            }
        }

        var offices = result
            .GroupBy(x => x.Code)
            .Select(g => g.First())
            .ToList();

        AssignIds(offices);

        return offices;
    }

    private static void AddPhones(Office office, TerminalImportItemDto terminal)
    {
        if (terminal.Phones?.Count > 0)
        {
            foreach (var p in terminal.Phones)
            {
                if (!string.IsNullOrWhiteSpace(p.Number))
                {
                    office.Phones.Add(new Phone
                    {
                        PhoneNumber = p.Number.Trim(),
                        Additional = p.Comment
                    });
                }
            }
        }

        if (office.Phones.Count == 0 && !string.IsNullOrWhiteSpace(terminal.MainPhone))
        {
            office.Phones.Add(new Phone
            {
                PhoneNumber = terminal.MainPhone.Trim()
            });
        }
    }

    private static void AssignIds(List<Office> offices)
    {
        int officeId = 1;
        int phoneId = 1;

        foreach (var o in offices)
        {
            o.Id = officeId++;

            foreach (var p in o.Phones)
            {
                p.Id = phoneId++;
                p.OfficeId = o.Id;
            }
        }
    }

    private static OfficeType ResolveType(TerminalImportItemDto t)
    {
        if (t.IsPvz == true) return OfficeType.PVZ;
        if (t.IsOffice == true) return OfficeType.WAREHOUSE;

        return OfficeType.POSTAMAT;
    }

    private static double ParseDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        return double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)
            ? d
            : 0;
    }

    private static AddressParts ParseAddressParts(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return new AddressParts(null, null, null);

        var original = address.Trim();
        var normalized = Regex.Replace(original, @"\s+", " ");

        string? apartment = null;

        var apartmentMatch = Regex.Match(
            normalized,
            @"(?:офис|оф\.|помещение|пом\.|квартира|кв\.|стр\.?|строение|корп\.?|корпус)\s*([A-Za-zА-Яа-я0-9\-\/]+)",
            RegexOptions.IgnoreCase);

        if (apartmentMatch.Success)
        {
            apartment = apartmentMatch.Groups[1].Value.Trim();
        }

        var houseMatch = Regex.Match(
            normalized,
            @"(?:,\s*|д\.?\s*|дом\s+)(\d+[A-Za-zА-Яа-я]?(?:[\/\-]\d+[A-Za-zА-Яа-я]?)?)",
            RegexOptions.IgnoreCase);

        string? houseNumber = null;

        if (houseMatch.Success)
        {
            houseNumber = houseMatch.Groups[1].Value.Trim();
        }
        else
        {
            var fallbackHouseMatch = Regex.Match(
                normalized,
                @"\b\d+[A-Za-zА-Яа-я]?\b",
                RegexOptions.IgnoreCase);

            if (fallbackHouseMatch.Success)
                houseNumber = fallbackHouseMatch.Value.Trim();
        }

        var street = normalized;

        if (!string.IsNullOrWhiteSpace(apartment))
        {
            street = Regex.Replace(
                street,
                @"(?:офис|оф\.|помещение|пом\.|квартира|кв\.|стр\.?|строение|корп\.?|корпус)\s*[A-Za-zА-Яа-я0-9\-\/]+",
                "",
                RegexOptions.IgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(houseNumber))
        {
            street = Regex.Replace(
                street,
                $@"(?:,\s*|д\.?\s*|дом\s+){Regex.Escape(houseNumber)}",
                "",
                RegexOptions.IgnoreCase);

            street = Regex.Replace(
                street,
                $@"\b{Regex.Escape(houseNumber)}\b",
                "",
                RegexOptions.IgnoreCase);
        }

        street = Regex.Replace(street, @"\s*,\s*", ", ");
        street = street.Trim(' ', ',', '.');

        return new AddressParts(
            string.IsNullOrWhiteSpace(street) ? original : street,
            houseNumber,
            apartment);
    }

    private static string? TryMatch(string value, string pattern)
    {
        var match = Regex.Match(value, pattern, RegexOptions.IgnoreCase);

        return match.Success && match.Groups.Count > 1
            ? match.Groups[1].Value.Trim()
            : null;
    }

    private static string? FormatWorkTime(WorktablesDto? worktables)
    {
        if (worktables?.Worktable is null || worktables.Worktable.Count == 0)
            return null;

        var parts = new List<string>();

        foreach (var item in worktables.Worktable)
        {
            var department = string.IsNullOrWhiteSpace(item.Department)
                ? "График"
                : item.Department.Trim();

            var days = new List<string>();

            AddDay(days, "Пн", item.Monday);
            AddDay(days, "Вт", item.Tuesday);
            AddDay(days, "Ср", item.Wednesday);
            AddDay(days, "Чт", item.Thursday);
            AddDay(days, "Пт", item.Friday);
            AddDay(days, "Сб", item.Saturday);
            AddDay(days, "Вс", item.Sunday);

            if (days.Count > 0)
                parts.Add($"{department}: {string.Join(", ", days)}");
        }

        return parts.Count == 0
            ? null
            : string.Join("; ", parts);
    }

    private static void AddDay(List<string> days, string dayName, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            days.Add($"{dayName} {value.Trim()}");
    }
    private sealed record AddressParts(
        string? Street,
        string? HouseNumber,
        string? Apartment);
}