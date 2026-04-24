using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using testStranaKart.Data;
using testStranaKart.Dtos;

namespace testStranaKart.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OfficesController : ControllerBase
{
    private readonly DellinDictionaryDbContext _dbContext;

    public OfficesController(DellinDictionaryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OfficeResponseDto>>> GetOffices(
        [FromQuery] string cityName,
        [FromQuery] string regionName,
        CancellationToken cancellationToken)
    {
        cityName = cityName?.Trim() ?? string.Empty;
        regionName = regionName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(cityName) || string.IsNullOrWhiteSpace(regionName))
        {
            return BadRequest(new { message = "Параметры cityName и regionName обязательны." });
        }

        var offices = await _dbContext.Offices
            .AsNoTracking()
            .Include(x => x.Phones)
            .Where(x =>
                x.AddressCity != null &&
                x.AddressRegion != null &&
                EF.Functions.ILike(x.AddressCity, $"%{cityName}%") &&
                EF.Functions.ILike(x.AddressRegion, $"%{regionName}%"))
            .Select(x => new OfficeResponseDto
            {
                Code = x.Code,
                Uuid = x.Uuid,
                CityCode = x.CityCode,
                CityName = x.AddressCity,
                RegionName = x.AddressRegion,
                Address = string.Join(", ", new[]
                {
                    x.AddressStreet,
                    x.AddressHouseNumber,
                    x.AddressApartment
                }.Where(v => !string.IsNullOrWhiteSpace(v))),
                Type = x.Type.ToString(),
                WorkTime = x.WorkTime,
                Latitude = x.Coordinates.Latitude,
                Longitude = x.Coordinates.Longitude,
                Phones = x.Phones.Select(p => p.PhoneNumber)
            })
            .ToListAsync(cancellationToken);

        if (offices.Count == 0)
        {
            return NotFound(new { message = "Офисы не найдены." });
        }

        return Ok(offices);
    }

    [HttpGet("city-code")]
    public async Task<ActionResult<CityCodeResponseDto>> GetCityCode(
        [FromQuery] string cityName,
        [FromQuery] string regionName,
        CancellationToken cancellationToken)
    {
        cityName = cityName?.Trim() ?? string.Empty;
        regionName = regionName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(cityName) || string.IsNullOrWhiteSpace(regionName))
        {
            return BadRequest(new { message = "Параметры cityName и regionName обязательны." });
        }

        var office = await _dbContext.Offices
            .AsNoTracking()
            .Where(x =>
                x.AddressCity != null &&
                x.AddressRegion != null &&
                EF.Functions.ILike(x.AddressCity, $"%{cityName}%") &&
                EF.Functions.ILike(x.AddressRegion, $"%{regionName}%"))
            .Select(x => new
            {
                x.CityCode,
                x.AddressCity,
                x.AddressRegion
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (office is null)
        {
            return NotFound(new { message = "Код города не найден." });
        }

        return Ok(new CityCodeResponseDto
        {
            CityName = office.AddressCity,
            RegionName = office.AddressRegion,
            CityCode = office.CityCode
        });
    }
}