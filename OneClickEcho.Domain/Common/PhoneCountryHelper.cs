namespace OneClickEcho.Domain.Common;

/// <summary>
/// Country from the international dial prefix of a phone number.
/// Longer prefixes are matched first, so 381 is Serbia and not a shorter code.
/// </summary>
public static class PhoneCountryHelper
{
    public const string UnknownCountryCode = "ZZ";

    private static readonly (string DialCode, string CountryCode, string CountryName)[] Prefixes =
    [
        ("1242", "BS", "Bahamas"),
        ("1246", "BB", "Barbados"),
        ("1264", "AI", "Anguilla"),
        ("1268", "AG", "Antigua and Barbuda"),
        ("1284", "VG", "British Virgin Islands"),
        ("1340", "VI", "U.S. Virgin Islands"),
        ("1441", "BM", "Bermuda"),
        ("1473", "GD", "Grenada"),
        ("1649", "TC", "Turks and Caicos Islands"),
        ("1664", "MS", "Montserrat"),
        ("1670", "MP", "Northern Mariana Islands"),
        ("1671", "GU", "Guam"),
        ("1684", "AS", "American Samoa"),
        ("1721", "SX", "Sint Maarten"),
        ("1758", "LC", "Saint Lucia"),
        ("1767", "DM", "Dominica"),
        ("1784", "VC", "Saint Vincent and the Grenadines"),
        ("1787", "PR", "Puerto Rico"),
        ("1809", "DO", "Dominican Republic"),
        ("1829", "DO", "Dominican Republic"),
        ("1849", "DO", "Dominican Republic"),
        ("1868", "TT", "Trinidad and Tobago"),
        ("1869", "KN", "Saint Kitts and Nevis"),
        ("1876", "JM", "Jamaica"),
        ("1939", "PR", "Puerto Rico"),
        ("381", "RS", "Serbia"),
        ("387", "BA", "Bosnia and Herzegovina"),
        ("385", "HR", "Croatia"),
        ("382", "ME", "Montenegro"),
        ("389", "MK", "North Macedonia"),
        ("386", "SI", "Slovenia"),
        ("383", "XK", "Kosovo"),
        ("355", "AL", "Albania"),
        ("359", "BG", "Bulgaria"),
        ("40", "RO", "Romania"),
        ("36", "HU", "Hungary"),
        ("43", "AT", "Austria"),
        ("49", "DE", "Germany"),
        ("39", "IT", "Italy"),
        ("33", "FR", "France"),
        ("44", "GB", "United Kingdom"),
        ("41", "CH", "Switzerland"),
        ("31", "NL", "Netherlands"),
        ("32", "BE", "Belgium"),
        ("34", "ES", "Spain"),
        ("351", "PT", "Portugal"),
        ("30", "GR", "Greece"),
        ("48", "PL", "Poland"),
        ("420", "CZ", "Czechia"),
        ("421", "SK", "Slovakia"),
        ("45", "DK", "Denmark"),
        ("46", "SE", "Sweden"),
        ("47", "NO", "Norway"),
        ("358", "FI", "Finland"),
        ("353", "IE", "Ireland"),
        ("352", "LU", "Luxembourg"),
        ("356", "MT", "Malta"),
        ("357", "CY", "Cyprus"),
        ("370", "LT", "Lithuania"),
        ("371", "LV", "Latvia"),
        ("372", "EE", "Estonia"),
        ("380", "UA", "Ukraine"),
        ("375", "BY", "Belarus"),
        ("373", "MD", "Moldova"),
        ("7", "RU", "Russia"),
        ("90", "TR", "Turkey"),
        ("971", "AE", "United Arab Emirates"),
        ("966", "SA", "Saudi Arabia"),
        ("972", "IL", "Israel"),
        ("20", "EG", "Egypt"),
        ("27", "ZA", "South Africa"),
        ("61", "AU", "Australia"),
        ("64", "NZ", "New Zealand"),
        ("86", "CN", "China"),
        ("81", "JP", "Japan"),
        ("82", "KR", "South Korea"),
        ("91", "IN", "India"),
        ("55", "BR", "Brazil"),
        ("52", "MX", "Mexico"),
        ("54", "AR", "Argentina"),
        ("1", "US", "United States / Canada")
    ];

    private static readonly (string DialCode, string CountryCode, string CountryName)[] PrefixesLongestFirst =
        Prefixes.OrderByDescending(p => p.DialCode.Length).ToArray();

    public static PhoneCountry Resolve(string? phoneNumber)
    {
        string digits = PhoneNumberHelper.ForSmsGateway(phoneNumber ?? string.Empty);
        if (string.IsNullOrEmpty(digits))
        {
            return PhoneCountry.Unknown;
        }

        foreach ((string dialCode, string countryCode, string countryName) in PrefixesLongestFirst)
        {
            if (digits.StartsWith(dialCode, StringComparison.Ordinal))
            {
                return new PhoneCountry(countryCode, countryName, dialCode);
            }
        }

        return PhoneCountry.Unknown;
    }
}

public sealed record PhoneCountry(string CountryCode, string CountryName, string DialCode)
{
    public static PhoneCountry Unknown { get; } = new(PhoneCountryHelper.UnknownCountryCode, "Unknown", string.Empty);
}
