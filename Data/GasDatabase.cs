using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealGasSystem;

/// <summary>
/// Immutable, offline substance catalogue. All records come from the generated
/// NIST table; nothing is fetched at runtime.
/// </summary>
internal static class GasDatabase
{
    internal static readonly IReadOnlyList<SubstanceDefinition> All = GasDataGenerated.All;

    /// <summary>
    /// Dry air is a model mixture, not a pure substance, so it is not part of the
    /// searchable pure-gas catalogue. It is used only to interpret Combustor's
    /// native "Air" species when computing mixture properties.
    /// </summary>
    internal static readonly SubstanceDefinition Air = new SubstanceDefinition
    {
        Key = "air",
        Name = "Air",
        Formula = "N2/O2/Ar",
        Cas = "mixture",
        Category = "Mixture",
        HazardClass = "Inert / asphyxiant",
        Ghs = "None",
        Nfpa = "0-0-0",
        Description = "Dry air, a model mixture of about 78% nitrogen, 21% oxygen and 1% argon by volume. It is used only to interpret Combustor's native Air species; it is not a pure substance.",
        Blurb = "Dry air model mixture used to interpret the game's native Air.",
        ColorHex = "#F0F5F7",
        MolarMass = 28.9647,
        ReferenceTemperatureK = 298.15,
        ReferencePressurePa = 101325,
        ReferenceDensityKgM3 = 1.1843,
        ReferenceCpJMolK = 29.10,
        ReferenceCvJMolK = 20.79,
        ReferenceViscosityPaS = 18.46e-6,
        ReferenceConductivityWmK = 0.0260,
        ReferencePhase = "gas",
        CriticalTemperatureK = 132.5,
        CriticalPressureMPa = 3.786,
        CriticalDensityKgM3 = 313.0,
        AcentricFactor = 0.035,
        NormalBoilingK = 78.8,
        DipoleDebye = 0,
        Shomate = null,
        ShomateRanges = null,
        CpTemperatures = null,
        CpValues = null,
        ViscosityExponent = 0.70,
        ConductivityExponent = 0.85,
        SimMolarMass = 1.0,
        SimHeatCapacity = 1.0,
        SimDiffusivity = 0.6,
        Oxidizer = false,
        SourceSummary = "Dry air model mixture; standard reference values (ISO 2533 / NIST air properties).",
        Notes = "Approximate composition by volume: 78.08% N2, 20.95% O2, 0.93% Ar, 0.04% CO2. Not a pure substance."
    };

    private static readonly Dictionary<string, SubstanceDefinition> ByKey =
        new Dictionary<string, SubstanceDefinition>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, SubstanceDefinition> ByName =
        new Dictionary<string, SubstanceDefinition>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, SubstanceDefinition> ByFormula =
        new Dictionary<string, SubstanceDefinition>(StringComparer.OrdinalIgnoreCase);

    internal static readonly string[] Categories =
    {
        "All", "Oxidizer", "Inert", "Flammable", "Compound", "Vapour", "Reactive"
    };

    static GasDatabase()
    {
        for (int i = 0; i < All.Count; i++)
        {
            SubstanceDefinition s = All[i];
            if (s == null)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(s.Key))
            {
                ByKey[s.Key] = s;
            }
            if (!string.IsNullOrEmpty(s.Name) && !ByName.ContainsKey(s.Name))
            {
                ByName[s.Name] = s;
            }
            if (!string.IsNullOrEmpty(s.Formula) && !ByFormula.ContainsKey(s.Formula))
            {
                ByFormula[s.Formula] = s;
            }
        }
    }

    internal static SubstanceDefinition Find(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        SubstanceDefinition found;
        if (ByName.TryGetValue(text, out found))
        {
            return found;
        }
        if (ByKey.TryGetValue(text, out found))
        {
            return found;
        }
        string normalized = Normalize(text);
        if (ByFormula.TryGetValue(normalized, out found))
        {
            return found;
        }
        for (int i = 0; i < All.Count; i++)
        {
            SubstanceDefinition s = All[i];
            if (s != null && (Normalize(s.Name) == normalized || Normalize(s.Formula) == normalized))
            {
                return s;
            }
        }
        return null;
    }

    internal static List<SubstanceDefinition> Search(string query, string category)
    {
        List<SubstanceDefinition> result = new List<SubstanceDefinition>();
        string q = Normalize(query);
        SubstanceDefinition exact = null;
        if (q.Length > 0)
        {
            ByFormula.TryGetValue(q, out exact);
            if (exact != null && !string.IsNullOrEmpty(category) && category != "All" && exact.Category != category)
            {
                exact = null;
            }
        }
        if (exact != null)
        {
            result.Add(exact);
        }
        for (int i = 0; i < All.Count; i++)
        {
            SubstanceDefinition s = All[i];
            if (s == null || s == exact)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(category) && category != "All" && s.Category != category)
            {
                continue;
            }
            if (q.Length == 0)
            {
                result.Add(s);
                continue;
            }
            string haystack = Normalize(s.Name + " " + s.Formula + " " + s.Key + " " + s.Cas);
            if (haystack.IndexOf(q, StringComparison.Ordinal) >= 0)
            {
                result.Add(s);
            }
        }
        return result;
    }

    internal static bool IsAirName(string name)
    {
        return Normalize(name) == "air";
    }

    internal static string Normalize(string text)    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        string lower = text.Trim().ToLowerInvariant();
        System.Text.StringBuilder sb = new System.Text.StringBuilder(lower.Length);
        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i];
            switch (c)
            {
                case '\u2080': sb.Append('0'); break;
                case '\u2081': sb.Append('1'); break;
                case '\u2082': sb.Append('2'); break;
                case '\u2083': sb.Append('3'); break;
                case '\u2084': sb.Append('4'); break;
                case '\u2085': sb.Append('5'); break;
                case '\u2086': sb.Append('6'); break;
                case '\u2087': sb.Append('7'); break;
                case '\u2088': sb.Append('8'); break;
                case '\u2089': sb.Append('9'); break;
                default:
                    if (!char.IsWhiteSpace(c) && c != '-' && c != '_')
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }
        return sb.ToString();
    }

    internal static string FormatNumber(double value, int decimals = 3)
    {
        if (!SubstanceDefinition.Finite(value))
        {
            return "-";
        }
        double abs = Math.Abs(value);
        if (abs != 0 && (abs >= 1e5 || abs < 1e-3))
        {
            return value.ToString("0.00E+00", CultureInfo.InvariantCulture);
        }
        return value.ToString("0." + new string('#', Math.Max(0, decimals)), CultureInfo.InvariantCulture);
    }
}
