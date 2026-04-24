namespace testStranaKart.Dtos;

public class OfficeResponseDto
{
    public string? Code { get; set; }

    public string? Uuid { get; set; }

    public int CityCode { get; set; }

    public string? CityName { get; set; }

    public string? RegionName { get; set; }

    public string? Address { get; set; }

    public string? Type { get; set; }

    public string? WorkTime { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public IEnumerable<string> Phones { get; set; } = [];
}