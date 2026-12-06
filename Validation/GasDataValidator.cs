using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealGasSystem;

internal sealed class GasDataValidationReport
{
    internal readonly List<string> Errors = new List<string>();
    internal readonly List<string> Warnings = new List<string>();
    internal bool Ok => Errors.Count == 0;
}

/// <summary>
/// Startup sanity check for the bundled table. It catches broken generated data
/// before the UI or the game solver touches it.
/// </summary>
internal static class GasDataValidator
{
    internal static GasDataValidationReport Run()
    {
        GasDataValidationReport report = new GasDataValidationReport();
        HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (GasDatabase.All.Count == 0)
        {
            report.Errors.Add("The substance table is empty.");
            return report;
        }

        for (int i = 0; i < GasDatabase.All.Count; i++)
        {
            SubstanceDefinition s = GasDatabase.All[i];
            if (s == null)
            {
                report.Errors.Add("Null record at index " + i);
                continue;
            }
            string where = string.IsNullOrEmpty(s.Name) ? "#" + i : s.Name;
            if (string.IsNullOrEmpty(s.Name))
            {
                report.Errors.Add(where + ": missing name");
            }
            else if (!names.Add(s.Name))
            {
                report.Errors.Add(where + ": duplicate name");
            }
            if (!string.IsNullOrEmpty(s.Key) && !keys.Add(s.Key))
            {
                report.Errors.Add(where + ": duplicate key");
            }
            if (string.IsNullOrEmpty(s.Formula))
            {
                report.Errors.Add(where + ": missing formula");
            }
            if (string.IsNullOrEmpty(s.Cas))
            {
                report.Warnings.Add(where + ": missing CAS");
            }
            if (!SubstanceDefinition.Finite(s.MolarMass) || s.MolarMass <= 0)
            {
                report.Errors.Add(where + ": invalid molar mass");
            }
            if (!SubstanceDefinition.Finite(s.ReferenceCpJMolK) || s.ReferenceCpJMolK <= 0)
            {
                report.Errors.Add(where + ": invalid reference Cp");
            }
            if (!SubstanceDefinition.Finite(s.ReferenceDensityKgM3) || s.ReferenceDensityKgM3 < 0)
            {
                report.Errors.Add(where + ": invalid reference density");
            }
            if (s.HasShomate)
            {
                if (s.ShomateRanges == null || s.ShomateRanges.Length != s.Shomate.Length + 1)
                {
                    report.Errors.Add(where + ": Shomate range count mismatch");
                }
                else
                {
                    for (int r = 0; r < s.ShomateRanges.Length - 1; r++)
                    {
                        if (!(s.ShomateRanges[r + 1] > s.ShomateRanges[r]))
                        {
                            report.Errors.Add(where + ": Shomate ranges are not increasing");
                            break;
                        }
                    }
                }
                for (int r = 0; r < s.Shomate.Length; r++)
                {
                    if (s.Shomate[r] == null || s.Shomate[r].Length < 5)
                    {
                        report.Errors.Add(where + ": incomplete Shomate row " + r);
                        break;
                    }
                }
            }
            else if (s.HasCpTable)
            {
                if (s.CpTemperatures.Length != s.CpValues.Length)
                {
                    report.Errors.Add(where + ": Cp table length mismatch");
                }
            }
            if (s.HasCritical)
            {
                if (!(s.CriticalTemperatureK > 0) || !(s.CriticalPressureMPa > 0))
                {
                    report.Errors.Add(where + ": invalid critical constants");
                }
            }
            else
            {
                report.Warnings.Add(where + ": critical constants unavailable");
            }
            if (!s.HasTransport)
            {
                report.Warnings.Add(where + ": transport data unavailable (shown as '-')");
            }
            if (!SubstanceDefinition.Finite(s.SimMolarMass) || s.SimMolarMass <= 0 ||
                !SubstanceDefinition.Finite(s.SimHeatCapacity) || s.SimHeatCapacity <= 0 ||
                !SubstanceDefinition.Finite(s.SimDiffusivity) || s.SimDiffusivity <= 0)
            {
                report.Errors.Add(where + ": invalid simulator parameters");
            }
            Color parsed;
            if (string.IsNullOrEmpty(s.ColorHex) || !ColorUtility.TryParseHtmlString(s.ColorHex, out parsed))
            {
                report.Warnings.Add(where + ": missing or invalid colour");
            }
        }

        return report;
    }
}
