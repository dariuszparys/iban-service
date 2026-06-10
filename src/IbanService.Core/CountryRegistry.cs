using System.Collections.Frozen;

namespace IbanService.Core;

/// <param name="BankCodeLength">
/// Number of leading BBAN digits that form the national bank code, for countries
/// where the service supports bank-code validation; 0 when unknown.
/// </param>
public sealed record CountryIbanSpec(string CountryCode, int IbanLength, int BankCodeLength = 0);

/// <summary>
/// ISO 13616 country data: IBAN length per country plus the country-name map
/// served by the /countries endpoint (kept identical to the Go service).
/// </summary>
public static class CountryRegistry
{
    public static bool TryGet(string countryCode, out CountryIbanSpec spec) =>
        Specs.TryGetValue(countryCode, out spec!);

    public static IReadOnlyDictionary<string, string> CountryNameToCode { get; } = new Dictionary<string, string>
    {
        ["Albania"] = "AL",
        ["Algeria"] = "DZ",
        ["Andorra"] = "AD",
        ["Angola"] = "AO",
        ["Austria"] = "AT",
        ["Azerbaijan"] = "AZ",
        ["Bahrain"] = "BH",
        ["Belgium"] = "BE",
        ["Benin"] = "BJ",
        ["Bosnia and Herzegovina"] = "BA",
        ["Brazil"] = "BR",
        ["British Virgin Islands"] = "VG",
        ["Bulgaria"] = "BG",
        ["Burkina Faso"] = "BF",
        ["Burundi"] = "BI",
        ["Cameroon"] = "CM",
        ["Cape Verde"] = "CV",
        ["Central African Republic"] = "FR",
        ["Congo"] = "CG",
        ["Costa Rica"] = "CR",
        ["Croatia"] = "HR",
        ["Cyprus"] = "CY",
        ["Czech Republic"] = "CZ",
        ["Denmark"] = "DK",
        ["Dominican Republic"] = "DO",
        ["Egypt"] = "EG",
        ["Estonia"] = "EE",
        ["Faroe Islands"] = "FO",
        ["Finland"] = "FI",
        ["France"] = "FR",
        ["French Guiana"] = "FR",
        ["French Polynesia"] = "FR",
        ["Gabon"] = "GA",
        ["Georgia"] = "GE",
        ["Germany"] = "DE",
        ["Gibraltar"] = "GI",
        ["Greece"] = "GR",
        ["Greenland"] = "GL",
        ["Guadeloupe"] = "FR",
        ["Guatemala"] = "GT",
        ["Guernsey"] = "GB",
        ["Hungary"] = "HU",
        ["Iceland"] = "IS",
        ["Iran"] = "IR",
        ["Ireland"] = "IE",
        ["Isle of Man"] = "GB",
        ["Israel"] = "IL",
        ["Italy"] = "IT",
        ["Ivory Coast"] = "CI",
        ["Jersey"] = "GB",
        ["Kazakhstan"] = "KZ",
        ["Kuwait"] = "KW",
        ["Latvia"] = "LV",
        ["Lebanon"] = "LB",
        ["Liechtenstein"] = "LI",
        ["Lithuania"] = "LT",
        ["Luxembourg"] = "LU",
        ["Macedonia"] = "MK",
        ["Madagascar"] = "MG",
        ["Mali"] = "ML",
        ["Malta"] = "MT",
        ["Martinique"] = "FR",
        ["Mauritania"] = "MR",
        ["Mauritius"] = "MU",
        ["Moldova"] = "MD",
        ["Monaco"] = "MC",
        ["Montenegro"] = "ME",
        ["Mozambique"] = "MZ",
        ["Netherlands"] = "NL",
        ["New Caledonia"] = "FR",
        ["Norway"] = "NO",
        ["Pakistan"] = "PK",
        ["Palestine, State of"] = "PS",
        ["Poland"] = "PL",
        ["Portugal"] = "PT",
        ["Romania"] = "RO",
        ["Réunion"] = "FR",
        ["Saint-Pierre and Miquelon"] = "FR",
        ["San Marino"] = "SM",
        ["Sao Tome and Principe"] = "PT",
        ["Saudi Arabia"] = "SA",
        ["Senegal"] = "SN",
        ["Serbia"] = "RS",
        ["Slovakia"] = "SK",
        ["Slovenia"] = "SI",
        ["Spain"] = "ES",
        ["Sweden"] = "SE",
        ["Switzerland"] = "CH",
        ["Tunisia"] = "TN",
        ["Turkey"] = "TR",
        ["Ukraine"] = "UA",
        ["United Arab Emirates"] = "AE",
        ["United Kingdom"] = "GB",
        ["Wallis and Futuna"] = "FR",
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, CountryIbanSpec> Specs = BuildSpecs();

    private static FrozenDictionary<string, CountryIbanSpec> BuildSpecs()
    {
        (string Code, int Length, int BankCodeLength)[] entries =
        [
            ("AD", 24, 0), ("AE", 23, 0), ("AL", 28, 0), ("AO", 25, 0), ("AT", 20, 5),
            ("AZ", 28, 0), ("BA", 20, 0), ("BE", 16, 3), ("BF", 27, 0), ("BG", 22, 0),
            ("BH", 22, 0), ("BI", 16, 0), ("BJ", 28, 0), ("BR", 29, 0), ("CG", 27, 0),
            ("CH", 21, 5), ("CI", 28, 0), ("CM", 27, 0), ("CR", 21, 0), ("CV", 25, 0),
            ("CY", 28, 0), ("CZ", 24, 0), ("DE", 22, 8), ("DK", 18, 0), ("DO", 28, 0),
            ("DZ", 24, 0), ("EE", 20, 0), ("EG", 27, 0), ("ES", 24, 0), ("FI", 18, 0),
            ("FO", 18, 0), ("FR", 27, 0), ("GA", 27, 0), ("GB", 22, 0), ("GE", 22, 0),
            ("GI", 23, 0), ("GL", 18, 0), ("GR", 27, 0), ("GT", 28, 0), ("HR", 21, 0),
            ("HU", 28, 0), ("IE", 22, 0), ("IL", 23, 0), ("IR", 26, 0), ("IS", 26, 0),
            ("IT", 27, 0), ("KW", 30, 0), ("KZ", 20, 0), ("LB", 28, 0), ("LI", 21, 5),
            ("LT", 20, 0), ("LU", 20, 3), ("LV", 21, 0), ("MC", 27, 0), ("MD", 24, 0),
            ("ME", 22, 0), ("MG", 27, 0), ("MK", 19, 0), ("ML", 28, 0), ("MR", 27, 0),
            ("MT", 31, 0), ("MU", 30, 0), ("MZ", 25, 0), ("NL", 18, 4), ("NO", 15, 0),
            ("PK", 24, 0), ("PL", 28, 0), ("PS", 29, 0), ("PT", 25, 0), ("RO", 24, 0),
            ("RS", 22, 0), ("SA", 24, 0), ("SE", 24, 0), ("SI", 19, 0), ("SK", 24, 0),
            ("SM", 27, 0), ("SN", 28, 0), ("TN", 24, 0), ("TR", 26, 0), ("UA", 29, 0),
            ("VG", 24, 0),
            // French territories with their own ISO codes share the FR format
            ("GF", 27, 0), ("GP", 27, 0), ("MQ", 27, 0), ("NC", 27, 0), ("PF", 27, 0),
            ("PM", 27, 0), ("RE", 27, 0), ("TF", 27, 0), ("WF", 27, 0), ("YT", 27, 0),
        ];

        return entries
            .Select(e => new CountryIbanSpec(e.Code, e.Length, e.BankCodeLength))
            .ToFrozenDictionary(s => s.CountryCode);
    }
}
