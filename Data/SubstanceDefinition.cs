using System;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// One scientific substance record. Values are stored in SI units and keep their
/// provenance. Missing data is represented by <see cref="double.NaN"/> and is shown
/// as "not available" in the UI rather than guessed.
/// </summary>
internal sealed class SubstanceDefinition
{
    public string Key;
    public string Name;
    public string Formula;
    public string Cas;
    public string Category;
    public string HazardClass;
    public string Ghs;
    public string Nfpa;
    public string Description;
    public string Blurb;
    public string ColorHex;

    public double MolarMass;                 // g/mol
    public double ReferenceTemperatureK;
    public double ReferencePressurePa;
    public double ReferenceDensityKgM3;
    public double ReferenceCpJMolK;
    public double ReferenceCvJMolK;
    public double ReferenceViscosityPaS;
    public double ReferenceConductivityWmK;
    public string ReferencePhase;

    public double CriticalTemperatureK;
    public double CriticalPressureMPa;
    public double CriticalDensityKgM3;
    public double AcentricFactor;
    public double NormalBoilingK;
    public double DipoleDebye;

    /// <summary>Shomate rows (A..G) for each temperature range.</summary>
    public double[][] Shomate;
    /// <summary>Range boundaries, length = Shomate.Length + 1.</summary>
    public double[] ShomateRanges;
    /// <summary>Optional tabulated Cp data for substances without a Shomate fit.</summary>
    public double[] CpTemperatures;
    public double[] CpValues;

    public double ViscosityExponent;
    public double ConductivityExponent;

    // Values handed to the game's continuum solver, in the game's Air-relative units.
    public double SimMolarMass;
    public double SimHeatCapacity;
    public double SimDiffusivity;

    public bool Oxidizer;
    public string SourceSummary;
    public string Notes;

    public bool HasTransport => Finite(ReferenceViscosityPaS) && Finite(ReferenceConductivityWmK);
    public bool HasCritical => Finite(CriticalTemperatureK) && Finite(CriticalPressureMPa);
    public bool HasShomate => Shomate != null && Shomate.Length > 0 && ShomateRanges != null;
    public bool HasCpTable => CpTemperatures != null && CpValues != null && CpTemperatures.Length > 1;

    public Color Color
    {
        get
        {
            Color parsed;
            if (!string.IsNullOrEmpty(ColorHex) && ColorUtility.TryParseHtmlString(ColorHex, out parsed))
            {
                return parsed;
            }
            return new Color(0.7f, 0.8f, 0.9f, 1f);
        }
    }

    public string FormulaDisplay => NativeUi.SubscriptFormula(Formula);

    public string CategoryDisplay
    {
        get
        {
            switch (Category)
            {
                case "Oxidizer": return NativeUi.Tr("Oxidizer", "Comburente");
                case "Inert": return NativeUi.Tr("Inert", "Inerte");
                case "Flammable": return NativeUi.Tr("Flammable", "Inflamable");
                case "Vapour": return NativeUi.Tr("Vapour", "Vapor");
                case "Reactive": return NativeUi.Tr("Reactive", "Reactivo");
                case "Mixture": return NativeUi.Tr("Mixture", "Mezcla");
                default: return NativeUi.Tr("Compound", "Compuesto");
            }
        }
    }

    internal static bool Finite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
