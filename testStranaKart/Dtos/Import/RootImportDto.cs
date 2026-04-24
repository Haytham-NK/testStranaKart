using System.Text.Json.Serialization;

namespace testStranaKart.Dtos.Import;

public class RootImportDto
{
    [JsonPropertyName("city")]
    public List<CityImportDto>? Cities { get; set; }
}

public class CityImportDto
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("cityID")]
    public int? CityId { get; set; }

    [JsonPropertyName("terminals")]
    public TerminalsContainerDto? Terminals { get; set; }
}

public class TerminalsContainerDto
{
    [JsonPropertyName("terminal")]
    public List<TerminalImportItemDto>? Terminal { get; set; }
}

public class TerminalImportItemDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("uid")]
    public string? Uid { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("fullAddress")]
    public string? FullAddress { get; set; }

    [JsonPropertyName("latitude")]
    public string? Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public string? Longitude { get; set; }

    [JsonPropertyName("isPVZ")]
    public bool? IsPvz { get; set; }

    [JsonPropertyName("isOffice")]
    public bool? IsOffice { get; set; }

    [JsonPropertyName("mainPhone")]
    public string? MainPhone { get; set; }

    [JsonPropertyName("phones")]
    public List<PhoneImportDto>? Phones { get; set; }

    [JsonPropertyName("worktables")]
    public WorktablesDto? Worktables { get; set; }
}

public class PhoneImportDto
{
    [JsonPropertyName("number")]
    public string? Number { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }
}

public class WorktablesDto
{
    [JsonPropertyName("worktable")]
    public List<WorktableImportDto>? Worktable { get; set; }
}

public class WorktableImportDto
{
    [JsonPropertyName("department")]
    public string? Department { get; set; }

    [JsonPropertyName("monday")]
    public string? Monday { get; set; }

    [JsonPropertyName("tuesday")]
    public string? Tuesday { get; set; }

    [JsonPropertyName("wednesday")]
    public string? Wednesday { get; set; }

    [JsonPropertyName("thursday")]
    public string? Thursday { get; set; }

    [JsonPropertyName("friday")]
    public string? Friday { get; set; }

    [JsonPropertyName("saturday")]
    public string? Saturday { get; set; }

    [JsonPropertyName("sunday")]
    public string? Sunday { get; set; }
}