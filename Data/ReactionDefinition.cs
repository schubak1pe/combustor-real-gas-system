using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// One real-gas reaction in the exact column set used by Combustor's
/// reactions.csv (format 9). Coefficients are stoichiometric; the game's
/// energyRelease unit is dimensionless, so the values are scaled to the
/// solver's heat capacity rather than copied as kJ/mol.
/// </summary>
internal sealed class ReactionDefinition
{
    internal string Key;
    internal string Name;
    internal string Title;
    internal string TitleEs;

    internal string ReactantA;
    internal float CoefA = 1f;
    internal string ReactantB;
    internal float CoefB = 1f;
    internal string ProductC;
    internal float CoefC = 1f;
    internal string ProductD;
    internal float CoefD;

    internal float MinAmountA = 0.05f;
    internal float MinAmountB = 0.08f;
    internal string Catalyst;
    internal float MinCatalyst;

    internal float IgnitionK;
    internal float MaxTemperatureK;
    internal float MinPressure;
    internal float MaxPressure = float.PositiveInfinity;

    internal float InductionTime = 1f;
    internal float ProgressDecay = 2f;
    internal float Rate = 3f;
    internal float EnergyRelease;

    internal string ColorHex = "#FFFFFF";
    internal string Blurb;
    internal string BlurbEs;
    internal string Source;

    internal Color Color
    {
        get
        {
            Color parsed;
            if (!string.IsNullOrEmpty(ColorHex) && ColorUtility.TryParseHtmlString(ColorHex, out parsed))
            {
                return parsed;
            }
            return new Color(0.85f, 0.9f, 1f, 1f);
        }
    }

    internal string DisplayTitle => NativeUi.Tr(Title, TitleEs);

    internal string Equation
    {
        get
        {
            string left = Term(CoefA, ReactantA) + " + " + Term(CoefB, ReactantB);
            string right = Term(CoefC, ProductC);
            if (!string.IsNullOrEmpty(ProductD))
            {
                right += " + " + Term(CoefD, ProductD);
            }
            return left + " -> " + right;
        }
    }

    internal string ConditionsText
    {
        get
        {
            string temperature;
            if (IgnitionK <= 0f)
            {
                temperature = MaxTemperatureK > 0f
                    ? NativeUi.Tr("spontaneous up to ", "espontánea hasta ") + NativeUi.Format(MaxTemperatureK, 0) + " K"
                    : NativeUi.Tr("spontaneous", "espontánea");
            }
            else if (MaxTemperatureK > 0f)
            {
                temperature = NativeUi.Format(IgnitionK, 0) + "-" + NativeUi.Format(MaxTemperatureK, 0) + " K";
            }
            else
            {
                temperature = "> " + NativeUi.Format(IgnitionK, 0) + " K";
            }

            string pressure = NativeUi.Tr("any pressure", "cualquier presión");
            if (MinPressure > 0f && !float.IsInfinity(MaxPressure))
            {
                pressure = NativeUi.Format(MinPressure, 0) + "-" + NativeUi.Format(MaxPressure, 0);
            }
            else if (MinPressure > 0f)
            {
                pressure = ">= " + NativeUi.Format(MinPressure, 0);
            }
            else if (!float.IsInfinity(MaxPressure))
            {
                pressure = "<= " + NativeUi.Format(MaxPressure, 0);
            }

            string text = temperature + " · " + pressure + " · " +
                          NativeUi.Format(InductionTime, 2) + " s · " +
                          NativeUi.Tr("rate ", "velocidad ") + NativeUi.Format(Rate, 2) + "/s";
            if (!string.IsNullOrEmpty(Catalyst))
            {
                text += " · " + NativeUi.Tr("catalyst ", "catalizador ") + Catalyst +
                        " " + NativeUi.Format(MinCatalyst, 2);
            }
            return text;
        }
    }

    internal string CsvLine
    {
        get
        {
            return string.Join(",",
                Csv(Name),
                "true",
                Csv(ReactantA),
                Num(CoefA),
                Csv(ReactantB),
                Num(CoefB),
                Csv(ProductC),
                Num(CoefC),
                string.IsNullOrEmpty(ProductD) ? "-" : Csv(ProductD),
                string.IsNullOrEmpty(ProductD) ? "0" : Num(CoefD),
                Num(MinAmountA),
                Num(MinAmountB),
                string.IsNullOrEmpty(Catalyst) ? "-" : Csv(Catalyst),
                string.IsNullOrEmpty(Catalyst) ? "0" : Num(MinCatalyst),
                Num(IgnitionK),
                Num(MaxTemperatureK),
                Num(MinPressure),
                float.IsInfinity(MaxPressure) ? "inf" : Num(MaxPressure),
                Num(InductionTime),
                Num(ProgressDecay),
                Num(Rate),
                Num(EnergyRelease),
                ColorHex);
        }
    }

    internal bool Involves(string species)
    {
        return Same(ReactantA, species) || Same(ReactantB, species) ||
               Same(ProductC, species) || Same(ProductD, species);
    }

    internal bool HasReactant(string species)
    {
        return Same(ReactantA, species) || Same(ReactantB, species);
    }

    internal bool IsBalanced(out string imbalance)
    {
        Dictionary<string, double> left = new Dictionary<string, double>(StringComparer.Ordinal);
        Dictionary<string, double> right = new Dictionary<string, double>(StringComparer.Ordinal);
        if (!AddFormula(left, FormulaOf(ReactantA), CoefA) ||
            !AddFormula(left, FormulaOf(ReactantB), CoefB) ||
            !AddFormula(right, FormulaOf(ProductC), CoefC) ||
            (!string.IsNullOrEmpty(ProductD) && !AddFormula(right, FormulaOf(ProductD), CoefD)))
        {
            imbalance = "formula could not be parsed";
            return false;
        }

        foreach (KeyValuePair<string, double> pair in left)
        {
            right.TryGetValue(pair.Key, out double other);
            if (Math.Abs(pair.Value - other) > 0.001)
            {
                imbalance = pair.Key + " " + pair.Value.ToString("0.###", CultureInfo.InvariantCulture) +
                            " -> " + other.ToString("0.###", CultureInfo.InvariantCulture);
                return false;
            }
        }
        foreach (KeyValuePair<string, double> pair in right)
        {
            if (!left.ContainsKey(pair.Key) && Math.Abs(pair.Value) > 0.001)
            {
                imbalance = pair.Key + " 0 -> " + pair.Value.ToString("0.###", CultureInfo.InvariantCulture);
                return false;
            }
        }
        imbalance = null;
        return true;
    }

    private static string FormulaOf(string species)
    {
        SubstanceDefinition definition = GasDatabase.Find(species);
        return definition != null && !string.IsNullOrEmpty(definition.Formula)
            ? definition.Formula
            : species;
    }

    private static bool AddFormula(Dictionary<string, double> side, string formula, float coefficient)
    {
        if (string.IsNullOrEmpty(formula) || coefficient <= 0f)
        {
            return true;
        }
        Dictionary<string, int> atoms = ParseFormula(formula);
        if (atoms == null)
        {
            return false;
        }
        foreach (KeyValuePair<string, int> pair in atoms)
        {
            side.TryGetValue(pair.Key, out double current);
            side[pair.Key] = current + pair.Value * (double)coefficient;
        }
        return true;
    }

    private static Dictionary<string, int> ParseFormula(string formula)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        int i = 0;
        while (i < formula.Length)
        {
            if (!char.IsUpper(formula[i]))
            {
                return null;
            }
            string element = formula[i].ToString();
            i++;
            while (i < formula.Length && char.IsLower(formula[i]))
            {
                element += formula[i];
                i++;
            }
            int count = 0;
            while (i < formula.Length && char.IsDigit(formula[i]))
            {
                count = count * 10 + (formula[i] - '0');
                i++;
            }
            if (count == 0)
            {
                count = 1;
            }
            counts.TryGetValue(element, out int existing);
            counts[element] = existing + count;
        }
        return counts.Count > 0 ? counts : null;
    }

    private static bool Same(string a, string b)
    {
        return !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static string Term(float coefficient, string species)
    {
        if (Math.Abs(coefficient - 1f) < 0.0001f)
        {
            return species;
        }
        return Num(coefficient) + " " + species;
    }

    private static string Num(float value)
    {
        if (float.IsNaN(value))
        {
            return "0";
        }
        return value.ToString("0.#####", CultureInfo.InvariantCulture);
    }

    private static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "-";
        }
        if (value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0)
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
