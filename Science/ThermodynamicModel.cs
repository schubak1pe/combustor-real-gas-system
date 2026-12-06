using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// One component of a gas mixture. A component can be a scientific record from
/// <see cref="GasDatabase"/> or a native Combustor gas that has no scientific entry.
/// </summary>
internal sealed class GasFraction
{
    internal SubstanceDefinition Substance;
    internal string NativeName;
    internal string DisplayName;
    internal string Formula;
    internal double Fraction;
    internal double NativeMolarMass;
    internal double NativeCp;
    internal double NativeDiffusivity;
    internal Color Color;

    internal bool HasScience => Substance != null;

    internal string Label
    {
        get
        {
            if (Substance != null)
            {
                return Substance.Name;
            }
            return string.IsNullOrEmpty(NativeName) ? "?" : NativeName;
        }
    }
}

/// <summary>
/// A read-only snapshot of one continuum cell or one component, with both the
/// game's native values and the physical estimate derived from them.
/// </summary>
internal sealed class GasSnapshot
{
    internal double TemperatureK;
    internal double PressureSim;
    internal double PressurePaEstimate;
    internal double Moles;
    internal double MassSim;
    internal double VelocityCells;
    internal double Mach;

    internal readonly List<GasFraction> Composition = new List<GasFraction>();

    internal double MolarMassGmol;
    internal double CpJMolK;
    internal double CvJMolK;
    internal double DensityKgM3;
    internal double ViscosityPaS;
    internal double ConductivityWmK;
    internal double Compressibility;
    internal double SpeedOfSoundMs;
    internal bool PressureEstimated = true;
    internal bool DensityEstimated = true;
    internal bool TransportEstimated;
    internal bool HasUnknownNative;
    internal string Phase = "Gas";
    internal string Note;

    internal SubstanceDefinition Dominant
    {
        get
        {
            GasFraction best = null;
            for (int i = 0; i < Composition.Count; i++)
            {
                GasFraction f = Composition[i];
                if (f.Substance != null && (best == null || f.Fraction > best.Fraction))
                {
                    best = f;
                }
            }
            return best != null ? best.Substance : null;
        }
    }

    internal bool HasScience
    {
        get
        {
            for (int i = 0; i < Composition.Count; i++)
            {
                if (Composition[i].Substance != null)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

/// <summary>
/// Physical property models. The game owns the continuum solver; this class only
/// evaluates material properties and diagnostics from verified data.
/// </summary>
internal static class ThermodynamicModel
{
    internal const double R = 8.31446261815324;       // J/(mol*K)
    internal const double AirMolarMass = 28.9647;     // g/mol
    internal const double AirCp = 29.10;              // J/(mol*K) at 298.15 K
    internal const double StandardPressurePa = 101325.0;
    internal const double StandardTemperatureK = 298.15;

    internal static double Cp(SubstanceDefinition s, double temperatureK)
    {
        if (s == null)
        {
            return double.NaN;
        }
        if (!SubstanceDefinition.Finite(temperatureK) || temperatureK <= 0)
        {
            return s.ReferenceCpJMolK;
        }
        if (s.HasShomate)
        {
            int range = RangeIndex(s.ShomateRanges, temperatureK);
            if (range >= 0 && range < s.Shomate.Length)
            {
                double[] c = s.Shomate[range];
                if (c != null && c.Length >= 5)
                {
                    double t = temperatureK / 1000.0;
                    double value = c[0] + c[1] * t + c[2] * t * t + c[3] * t * t * t + c[4] / (t * t);
                    if (SubstanceDefinition.Finite(value) && value > 0.1)
                    {
                        return value;
                    }
                }
            }
        }
        if (s.HasCpTable)
        {
            return Interpolate(s.CpTemperatures, s.CpValues, temperatureK);
        }
        return s.ReferenceCpJMolK;
    }

    internal static double Cv(SubstanceDefinition s, double temperatureK)
    {
        double cp = Cp(s, temperatureK);
        if (!SubstanceDefinition.Finite(cp))
        {
            return double.NaN;
        }
        return Math.Max(0.1, cp - R);
    }

    internal static double Viscosity(SubstanceDefinition s, double temperatureK)
    {
        if (s == null || !SubstanceDefinition.Finite(s.ReferenceViscosityPaS))
        {
            return double.NaN;
        }
        if (!SubstanceDefinition.Finite(temperatureK) || temperatureK <= 0)
        {
            return s.ReferenceViscosityPaS;
        }
        double n = SubstanceDefinition.Finite(s.ViscosityExponent) ? s.ViscosityExponent : 0.75;
        double ratio = temperatureK / s.ReferenceTemperatureK;
        double value = s.ReferenceViscosityPaS * Math.Pow(ratio, n);
        return SubstanceDefinition.Finite(value) && value > 0 ? value : s.ReferenceViscosityPaS;
    }

    internal static double Conductivity(SubstanceDefinition s, double temperatureK)
    {
        if (s == null || !SubstanceDefinition.Finite(s.ReferenceConductivityWmK))
        {
            return double.NaN;
        }
        if (!SubstanceDefinition.Finite(temperatureK) || temperatureK <= 0)
        {
            return s.ReferenceConductivityWmK;
        }
        double n = SubstanceDefinition.Finite(s.ConductivityExponent) ? s.ConductivityExponent : 0.85;
        double ratio = temperatureK / s.ReferenceTemperatureK;
        double value = s.ReferenceConductivityWmK * Math.Pow(ratio, n);
        return SubstanceDefinition.Finite(value) && value > 0 ? value : s.ReferenceConductivityWmK;
    }

    /// <summary>
    /// Peng-Robinson compressibility factor for the gas root. At low pressure this
    /// returns values very close to 1. If critical data is missing the ideal-gas
    /// value is returned and the caller marks the estimate.
    /// </summary>
    internal static double Compressibility(SubstanceDefinition s, double temperatureK, double pressurePa)
    {
        if (s == null || !s.HasCritical)
        {
            return 1.0;
        }
        double w = SubstanceDefinition.Finite(s.AcentricFactor) ? s.AcentricFactor : 0.0;
        return CompressibilityFromCritical(
            temperatureK,
            pressurePa,
            s.CriticalTemperatureK,
            s.CriticalPressureMPa * 1e6,
            w);
    }

    internal static double CompressibilityFromCritical(
        double temperatureK,
        double pressurePa,
        double criticalT,
        double criticalP,
        double acentric)
    {
        if (!SubstanceDefinition.Finite(temperatureK) || !SubstanceDefinition.Finite(pressurePa) ||
            temperatureK <= 0 || pressurePa <= 0 ||
            !SubstanceDefinition.Finite(criticalT) || !SubstanceDefinition.Finite(criticalP) ||
            criticalT <= 0 || criticalP <= 0)
        {
            return 1.0;
        }

        double tr = temperatureK / criticalT;
        if (tr < 0.05)
        {
            tr = 0.05;
        }
        double kappa = 0.37464 + 1.54226 * acentric - 0.26992 * acentric * acentric;
        double alpha = 1.0 + kappa * (1.0 - Math.Sqrt(tr));
        alpha *= alpha;

        double a = 0.45724 * R * R * criticalT * criticalT / criticalP * alpha;
        double b = 0.07780 * R * criticalT / criticalP;
        double A = a * pressurePa / (R * R * temperatureK * temperatureK);
        double B = b * pressurePa / (R * temperatureK);

        double c2 = -(1.0 - B);
        double c1 = A - 3.0 * B * B - 2.0 * B;
        double c0 = -(A * B - B * B - B * B * B);

        double z = LargestPositiveRoot(c2, c1, c0);
        if (!SubstanceDefinition.Finite(z) || z < 0.05 || z > 20.0)
        {
            return 1.0;
        }
        return z;
    }

    internal static double Density(SubstanceDefinition s, double temperatureK, double pressurePa)
    {
        if (s == null || !SubstanceDefinition.Finite(s.MolarMass))
        {
            return double.NaN;
        }
        if (!SubstanceDefinition.Finite(pressurePa) || pressurePa <= 0)
        {
            return 0.0;
        }
        if (!SubstanceDefinition.Finite(temperatureK) || temperatureK <= 0)
        {
            return double.NaN;
        }
        double z = Compressibility(s, temperatureK, pressurePa);
        double molarMassKg = s.MolarMass / 1000.0;
        return pressurePa * molarMassKg / (z * R * temperatureK);
    }

    internal static double SpeedOfSound(SubstanceDefinition s, double temperatureK)
    {
        if (s == null || !SubstanceDefinition.Finite(s.MolarMass) || s.MolarMass <= 0)
        {
            return double.NaN;
        }
        double cp = Cp(s, temperatureK);
        double cv = Cv(s, temperatureK);
        if (!SubstanceDefinition.Finite(cp) || !SubstanceDefinition.Finite(cv) || cv <= 0)
        {
            return double.NaN;
        }
        double gamma = Math.Max(1.0, cp / cv);
        return Math.Sqrt(gamma * R * temperatureK / (s.MolarMass / 1000.0));
    }

    internal static string Phase(SubstanceDefinition s, double temperatureK, double pressurePa)
    {
        if (s == null)
        {
            return "Gas";
        }
        if (s.HasCritical && temperatureK > s.CriticalTemperatureK && pressurePa > s.CriticalPressureMPa * 1e6)
        {
            return "Supercritical";
        }
        if (s.HasCritical && pressurePa > s.CriticalPressureMPa * 1e6)
        {
            return "Dense / liquid (not modelled)";
        }
        if (SubstanceDefinition.Finite(s.NormalBoilingK) && temperatureK < s.NormalBoilingK &&
            pressurePa >= StandardPressurePa)
        {
            return "Liquid (not modelled)";
        }
        return "Gas";
    }

    internal static double SimPressureToPascal(double pressureSim, Il2CppGasSim.SimSettings settings)
    {
        if (!SubstanceDefinition.Finite(pressureSim))
        {
            return double.NaN;
        }
        double ambientT = settings != null && SubstanceDefinition.Finite(settings.ambientTemperature)
            ? settings.ambientTemperature
            : 300.0;
        double ambientAmount = settings != null && SubstanceDefinition.Finite(settings.ambientAmount)
            ? settings.ambientAmount
            : 1.0;
        if (ambientT <= 0)
        {
            ambientT = 300.0;
        }
        if (ambientAmount <= 0.0001 || (settings != null && settings.vacuumAmbient))
        {
            ambientAmount = 1.0;
            ambientT = 300.0;
        }
        double scale = StandardPressurePa / (ambientT * ambientAmount);
        return pressureSim * scale;
    }

    internal static double MixtureMolarMass(List<GasFraction> composition)
    {
        double sum = 0;
        double total = 0;
        for (int i = 0; i < composition.Count; i++)
        {
            GasFraction f = composition[i];
            if (f.Substance == null)
            {
                continue;
            }
            double m = f.Substance.MolarMass;
            if (SubstanceDefinition.Finite(m) && m > 0)
            {
                sum += f.Fraction * m;
                total += f.Fraction;
            }
        }
        return total > 0 ? sum / total : double.NaN;
    }

    internal static double MixtureCp(List<GasFraction> composition, double temperatureK)
    {
        double sum = 0;
        double total = 0;
        for (int i = 0; i < composition.Count; i++)
        {
            GasFraction f = composition[i];
            if (f.Substance == null)
            {
                continue;
            }
            double cp = Cp(f.Substance, temperatureK);
            if (SubstanceDefinition.Finite(cp) && cp > 0)
            {
                sum += f.Fraction * cp;
                total += f.Fraction;
            }
        }
        return total > 0 ? sum / total : double.NaN;
    }

    internal static double MixtureViscosity(List<GasFraction> composition, double temperatureK)
    {
        int n = composition.Count;
        if (n == 0)
        {
            return double.NaN;
        }
        double[] x = new double[n];
        double[] mu = new double[n];
        double[] mm = new double[n];
        double total = 0;
        for (int i = 0; i < n; i++)
        {
            GasFraction f = composition[i];
            x[i] = Math.Max(0, f.Fraction);
            total += x[i];
            mu[i] = f.Substance != null ? Viscosity(f.Substance, temperatureK) : double.NaN;
            mm[i] = f.Substance != null ? f.Substance.MolarMass : f.NativeMolarMass;
        }
        if (total <= 0)
        {
            return double.NaN;
        }
        for (int i = 0; i < n; i++)
        {
            x[i] /= total;
        }
        double sum = 0;
        double weight = 0;
        for (int i = 0; i < n; i++)
        {
            if (!SubstanceDefinition.Finite(mu[i]) || mu[i] <= 0 || !SubstanceDefinition.Finite(mm[i]) || mm[i] <= 0)
            {
                continue;
            }
            double denom = 0;
            for (int j = 0; j < n; j++)
            {
                if (!SubstanceDefinition.Finite(mu[j]) || mu[j] <= 0 || !SubstanceDefinition.Finite(mm[j]) || mm[j] <= 0)
                {
                    continue;
                }
                double phi = Math.Sqrt(1.0 / 8.0) *
                             Math.Pow(1.0 + mm[i] / mm[j], -0.5) *
                             Math.Pow(1.0 + Math.Sqrt(mu[i] / mu[j]) * Math.Pow(mm[j] / mm[i], 0.25), 2.0);
                denom += x[j] * phi;
            }
            if (denom > 0)
            {
                sum += x[i] * mu[i] / denom;
                weight += x[i];
            }
        }
        return weight > 0 ? sum / weight : double.NaN;
    }

    internal static double MixtureConductivity(List<GasFraction> composition, double temperatureK)
    {
        double sum = 0;
        double total = 0;
        for (int i = 0; i < composition.Count; i++)
        {
            GasFraction f = composition[i];
            double k = f.Substance != null ? Conductivity(f.Substance, temperatureK) : double.NaN;
            if (SubstanceDefinition.Finite(k) && k > 0)
            {
                sum += f.Fraction * k;
                total += f.Fraction;
            }
        }
        return total > 0 ? sum / total : double.NaN;
    }

    internal static double MixtureCompressibility(
        List<GasFraction> composition,
        double temperatureK,
        double pressurePa)
    {
        double tc = 0;
        double pc = 0;
        double w = 0;
        double total = 0;
        for (int i = 0; i < composition.Count; i++)
        {
            GasFraction f = composition[i];
            if (f.Substance == null || !f.Substance.HasCritical)
            {
                continue;
            }
            tc += f.Fraction * f.Substance.CriticalTemperatureK;
            pc += f.Fraction * f.Substance.CriticalPressureMPa * 1e6;
            w += f.Fraction * (SubstanceDefinition.Finite(f.Substance.AcentricFactor) ? f.Substance.AcentricFactor : 0);
            total += f.Fraction;
        }
        if (total <= 0)
        {
            return 1.0;
        }
        return CompressibilityFromCritical(temperatureK, pressurePa, tc / total, pc / total, w / total);
    }

    internal static double MixtureDensity(
        List<GasFraction> composition,
        double temperatureK,
        double pressurePa,
        double molarMassGmol)
    {
        if (!SubstanceDefinition.Finite(molarMassGmol) || molarMassGmol <= 0 ||
            !SubstanceDefinition.Finite(temperatureK) || temperatureK <= 0 ||
            !SubstanceDefinition.Finite(pressurePa) || pressurePa <= 0)
        {
            return 0;
        }
        double z = MixtureCompressibility(composition, temperatureK, pressurePa);
        return pressurePa * (molarMassGmol / 1000.0) / (z * R * temperatureK);
    }

    internal static string MixturePhase(
        List<GasFraction> composition,
        double temperatureK,
        double pressurePa)
    {
        if (composition == null || composition.Count == 0)
        {
            return "Vacuum";
        }
        if (pressurePa <= 0)
        {
            return "Vacuum";
        }
        if (composition.Count == 1 && composition[0].Substance != null)
        {
            return Phase(composition[0].Substance, temperatureK, pressurePa);
        }
        for (int i = 0; i < composition.Count; i++)
        {
            if (composition[i].Substance != null)
            {
                return Phase(composition[i].Substance, temperatureK, pressurePa);
            }
        }
        return "Gas";
    }

    private static int RangeIndex(double[] ranges, double temperatureK)
    {
        if (ranges == null || ranges.Length < 2)
        {
            return 0;
        }
        for (int i = 0; i < ranges.Length - 1; i++)
        {
            if (temperatureK >= ranges[i] && temperatureK <= ranges[i + 1])
            {
                return Math.Min(i, ranges.Length - 2);
            }
        }
        if (temperatureK < ranges[0])
        {
            return 0;
        }
        return ranges.Length - 2;
    }

    private static double Interpolate(double[] xs, double[] ys, double x)
    {
        if (xs == null || ys == null || xs.Length < 2 || ys.Length < xs.Length)
        {
            return double.NaN;
        }
        if (x <= xs[0])
        {
            return ys[0];
        }
        if (x >= xs[xs.Length - 1])
        {
            return ys[xs.Length - 1];
        }
        for (int i = 0; i < xs.Length - 1; i++)
        {
            if (x <= xs[i + 1])
            {
                double span = xs[i + 1] - xs[i];
                if (span <= 0)
                {
                    return ys[i];
                }
                double t = (x - xs[i]) / span;
                return ys[i] + t * (ys[i + 1] - ys[i]);
            }
        }
        return ys[ys.Length - 1];
    }

    private static double LargestPositiveRoot(double c2, double c1, double c0)
    {
        // Z^3 + c2 Z^2 + c1 Z + c0 = 0. Scan for sign changes and bisect.
        double previousZ = 0.01;
        double previousV = Eval(previousZ, c2, c1, c0);
        double best = double.NaN;
        for (int i = 1; i <= 600; i++)
        {
            double z = 0.01 + i * 0.01;
            double v = Eval(z, c2, c1, c0);
            if (previousV == 0)
            {
                best = previousZ;
            }
            else if (previousV * v < 0)
            {
                double lo = previousZ;
                double hi = z;
                for (int k = 0; k < 80; k++)
                {
                    double mid = 0.5 * (lo + hi);
                    double mv = Eval(mid, c2, c1, c0);
                    if (previousV * mv <= 0)
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                        previousV = mv;
                    }
                }
                best = 0.5 * (lo + hi);
            }
            previousZ = z;
            previousV = v;
        }
        return best;
    }

    private static double Eval(double z, double c2, double c1, double c0)
    {
        return ((z + c2) * z + c1) * z + c0;
    }
}
