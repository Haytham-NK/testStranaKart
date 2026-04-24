namespace testStranaKart.Services;

public static class AddressParser
{
    private static readonly string[] SettlementPrefixes =
    {
        "г. ",
        "город ",
        "пос. ",
        "п. ",
        "дер. ",
        "д. ",
        "с. ",
        "село ",
        "рп ",
        "пгт "
    };

    private static readonly string[] SettlementSuffixes =
    {
        " г",
        " г.",
        " город",
        " с",
        " с.",
        " село",
        " д",
        " д.",
        " дер",
        " дер.",
        " п",
        " п.",
        " пос",
        " пос.",
        " пгт",
        " рп",
        " тер",
        " тер."
    };

    public static string? ExtractRegion(string? fullAddress)
    {
        if (string.IsNullOrWhiteSpace(fullAddress))
            return null;

        var parts = SplitAddress(fullAddress);

        if (parts.Count < 2)
            return null;

        for (var i = 1; i < parts.Count; i++)
        {
            var part = parts[i];

            if (IsRegion(part))
                return part;

            if (IsFederalCity(part))
                return NormalizeSettlementName(part);
        }

        return null;
    }

    public static string? ExtractCity(string? fullAddress, string? fallbackCityName)
    {
        if (string.IsNullOrWhiteSpace(fullAddress))
            return NormalizeSettlementName(fallbackCityName);

        var parts = SplitAddress(fullAddress);

        if (parts.Count == 0)
            return NormalizeSettlementName(fallbackCityName);

        foreach (var part in parts.Skip(1))
        {
            if (IsRegion(part) || IsGarbage(part))
                continue;

            var normalized = NormalizeSettlementName(part);

            if (string.IsNullOrWhiteSpace(normalized))
                continue;

            if (normalized.Length < 2)
                continue;

            if (IsGarbage(normalized))
                continue;

            if (LooksLikeDistrict(normalized))
                continue;

            return normalized;
        }

        return NormalizeSettlementName(fallbackCityName);
    }

    private static List<string> SplitAddress(string fullAddress)
    {
        return fullAddress
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();
    }

    private static string? NormalizeSettlementName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var result = value.Trim();

        foreach (var prefix in SettlementPrefixes)
        {
            if (result.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                result = result[prefix.Length..].Trim();
                break;
            }
        }

        foreach (var suffix in SettlementSuffixes)
        {
            if (result.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                result = result[..^suffix.Length].Trim();
                break;
            }
        }

        return result.Trim(' ', '.', ',');
    }

    private static bool IsRegion(string value)
    {
        return value.Contains("обл", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("край", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("респ", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("округ", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("АО", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGarbage(string value)
    {
        return value.Contains("ул", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("шоссе", StringComparison.OrdinalIgnoreCase) ||
               value.EndsWith(" ш", StringComparison.OrdinalIgnoreCase) ||
               value.Contains(" ш ", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("ш.", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("пр-кт", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("просп", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("проезд", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("пер", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("б-р", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("бул", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("дом", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("стр", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("корп", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("кв", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("лит", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("территория", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("промзона", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("км", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("район", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("р-н", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("м.р.", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("городское поселение", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("муниципальный", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("волость", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("сельсовет", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("аэропорт", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFederalCity(string value)
    {
        return value.Contains("Москва", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Санкт-Петербург", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Севастополь", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeDistrict(string value)
    {
        return value.EndsWith(" р-н", StringComparison.OrdinalIgnoreCase) ||
               value.EndsWith(" район", StringComparison.OrdinalIgnoreCase) ||
               value.EndsWith(" у", StringComparison.OrdinalIgnoreCase) ||
               value.EndsWith(" у.", StringComparison.OrdinalIgnoreCase);
    }
}