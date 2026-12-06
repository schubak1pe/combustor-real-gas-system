using System;
using Il2CppGasSim;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Reads the game's continuum grid and turns one cell into a scientific snapshot.
/// It never writes to the grid.
/// </summary>
internal static class GasStateReader
{
    internal static GasSnapshot ReadCell(GasSimulation simulation, int x, int y)
    {
        try
        {
            return ReadCellUnsafe(simulation, x, y);
        }
        catch (Exception ex)
        {
            GasSnapshot snapshot = new GasSnapshot();
            snapshot.Note = "Unable to read this cell: " + ex.Message;
            return snapshot;
        }
    }

    private static GasSnapshot ReadCellUnsafe(GasSimulation simulation, int x, int y)
    {
        GasSnapshot snapshot = new GasSnapshot();
        if (simulation == null || simulation.Grid == null)
        {
            snapshot.Note = "No simulation loaded.";
            return snapshot;
        }

        GasGrid grid = simulation.Grid;
        if (!grid.InBounds(x, y))
        {
            snapshot.Note = "Cell is outside the grid.";
            return snapshot;
        }

        int cell = grid.Index(x, y);
        SimSettings settings = simulation.settings;
        double ambient = settings != null && SubstanceDefinition.Finite(settings.ambientTemperature)
            ? settings.ambientTemperature
            : 300.0;

        double temperature = grid.Temperature[cell];
        if (!SubstanceDefinition.Finite(temperature) || temperature <= 0)
        {
            temperature = ambient;
        }
        snapshot.TemperatureK = temperature;

        double pressure = grid.Pressure[cell];
        if (!SubstanceDefinition.Finite(pressure))
        {
            pressure = 0;
        }
        snapshot.PressureSim = pressure;
        snapshot.PressurePaEstimate = ThermodynamicModel.SimPressureToPascal(pressure, settings);
        snapshot.Moles = SubstanceDefinition.Finite(grid.Moles[cell]) ? grid.Moles[cell] : 0;
        snapshot.MassSim = SubstanceDefinition.Finite(grid.Mass[cell]) ? grid.Mass[cell] : 0;

        double vx = SubstanceDefinition.Finite(grid.VelX[cell]) ? grid.VelX[cell] : 0;
        double vy = SubstanceDefinition.Finite(grid.VelY[cell]) ? grid.VelY[cell] : 0;
        snapshot.VelocityCells = Math.Sqrt(vx * vx + vy * vy);
        try
        {
            double mach = grid.MachAt(cell);
            snapshot.Mach = SubstanceDefinition.Finite(mach) ? mach : 0;
        }
        catch
        {
            snapshot.Mach = 0;
        }

        ReadComposition(grid, cell, snapshot);
        Finish(snapshot, temperature, snapshot.PressurePaEstimate);
        snapshot.Note = "Pressure is converted from the game's pressure units by treating the sandbox ambient as 1 atm. Density uses Peng-Robinson; transport uses NIST-fitted power laws.";
        return snapshot;
    }

    internal static GasSnapshot ReadInjector(GasSimulation simulation, Generator generator)
    {
        try
        {
            return ReadInjectorUnsafe(simulation, generator);
        }
        catch (Exception ex)
        {
            GasSnapshot snapshot = new GasSnapshot();
            snapshot.Note = "Unable to read this injector: " + ex.Message;
            return snapshot;
        }
    }

    private static GasSnapshot ReadInjectorUnsafe(GasSimulation simulation, Generator generator)
    {
        GasSnapshot snapshot = generator != null
            ? ReadCell(simulation, generator.x, generator.y)
            : new GasSnapshot();

        if (generator == null || simulation == null || simulation.Grid == null)
        {
            return snapshot;
        }

        GasGrid grid = simulation.Grid;
        if (generator.species < 0 || generator.species >= grid.SpeciesCount)
        {
            snapshot.Note = "Injector gas index is outside the current species list.";
            return snapshot;
        }

        snapshot.Composition.Clear();
        GasFraction fraction = MakeFraction(grid.Species[generator.species], 1.0);
        if (fraction != null)
        {
            snapshot.Composition.Add(fraction);
        }

        double temperature = generator.temperature;
        if (!SubstanceDefinition.Finite(temperature) || temperature <= 0)
        {
            temperature = snapshot.TemperatureK;
        }
        if (!SubstanceDefinition.Finite(temperature) || temperature <= 0)
        {
            temperature = simulation.settings != null ? simulation.settings.ambientTemperature : 300.0;
        }
        snapshot.TemperatureK = temperature;

        Finish(snapshot, temperature, snapshot.PressurePaEstimate);
        snapshot.Note = "Composition is the injector's selected gas. Pressure and the remaining state are read from the cell at the injector.";
        return snapshot;
    }

    internal static GasSnapshot ReadEmpty(double temperatureK, double pressurePa)
    {
        GasSnapshot snapshot = new GasSnapshot();
        snapshot.TemperatureK = temperatureK;
        snapshot.PressurePaEstimate = pressurePa;
        snapshot.Note = "No gas in this cell.";
        return snapshot;
    }

    internal static void ReadComposition(GasGrid grid, int cell, GasSnapshot snapshot)
    {
        snapshot.Composition.Clear();
        if (grid == null || grid.Species == null)
        {
            return;
        }

        int speciesCount = grid.SpeciesCount;
        if (speciesCount <= 0)
        {
            return;
        }

        int start = cell * speciesCount;
        double total = 0;
        for (int s = 0; s < speciesCount; s++)
        {
            int index = start + s;
            if (index < 0 || index >= grid.Amount.Length)
            {
                continue;
            }
            double amount = grid.Amount[index];
            if (SubstanceDefinition.Finite(amount) && amount > 1e-9)
            {
                total += amount;
            }
        }

        if (total <= 0)
        {
            return;
        }

        for (int s = 0; s < speciesCount; s++)
        {
            int index = start + s;
            if (index < 0 || index >= grid.Amount.Length)
            {
                continue;
            }
            double amount = grid.Amount[index];
            if (!SubstanceDefinition.Finite(amount) || amount <= 1e-9)
            {
                continue;
            }
            GasFraction fraction = MakeFraction(grid.Species[s], amount / total);
            if (fraction != null)
            {
                snapshot.Composition.Add(fraction);
            }
        }
    }

    internal static GasFraction MakeFraction(SpeciesDef definition, double fraction)
    {
        GasFraction f = new GasFraction();
        f.Fraction = fraction;
        f.NativeMolarMass = 1;
        f.NativeCp = 1;
        f.NativeDiffusivity = 1;
        f.Color = new Color(0.7f, 0.8f, 0.9f, 1f);
        if (definition == null)
        {
            f.NativeName = "?";
            f.DisplayName = "?";
            f.Formula = "";
            return f;
        }

        string name = null;
        try
        {
            name = definition.DisplayName;
        }
        catch
        {
        }
        if (string.IsNullOrEmpty(name))
        {
            name = definition.name;
        }
        if (string.IsNullOrEmpty(name))
        {
            name = "?";
        }

        f.NativeName = name;
        f.DisplayName = name;
        f.NativeMolarMass = definition.molarMass;
        f.NativeCp = definition.heatCapacity;
        f.NativeDiffusivity = definition.diffusivity;
        try
        {
            f.Color = definition.color;
        }
        catch
        {
        }

        SubstanceDefinition science = GasDatabase.Find(name);
        if (science == null && GasDatabase.IsAirName(name))
        {
            science = GasDatabase.Air;
        }
        if (science != null)
        {
            f.Substance = science;
            f.DisplayName = science.Name;
            f.Formula = science.Formula;
            f.Color = science.Color;
        }
        else
        {
            f.Formula = "";
        }
        return f;
    }

    private static void Finish(GasSnapshot snapshot, double temperatureK, double pressurePa)
    {
        if (snapshot.Composition.Count == 0)
        {
            snapshot.Phase = pressurePa > 0 ? "Vacuum" : "Vacuum";
            snapshot.MolarMassGmol = double.NaN;
            return;
        }

        snapshot.MolarMassGmol = ThermodynamicModel.MixtureMolarMass(snapshot.Composition);
        snapshot.CpJMolK = ThermodynamicModel.MixtureCp(snapshot.Composition, temperatureK);
        snapshot.CvJMolK = snapshot.CpJMolK - ThermodynamicModel.R;
        snapshot.ViscosityPaS = ThermodynamicModel.MixtureViscosity(snapshot.Composition, temperatureK);
        snapshot.ConductivityWmK = ThermodynamicModel.MixtureConductivity(snapshot.Composition, temperatureK);
        snapshot.Compressibility = ThermodynamicModel.MixtureCompressibility(snapshot.Composition, temperatureK, pressurePa);
        snapshot.DensityKgM3 = ThermodynamicModel.MixtureDensity(
            snapshot.Composition,
            temperatureK,
            pressurePa,
            snapshot.MolarMassGmol);
        snapshot.SpeedOfSoundMs = SpeedOfSound(snapshot, temperatureK);
        snapshot.Phase = ThermodynamicModel.MixturePhase(snapshot.Composition, temperatureK, pressurePa);

        bool estimated = false;
        bool unknownNative = false;
        for (int i = 0; i < snapshot.Composition.Count; i++)
        {
            GasFraction f = snapshot.Composition[i];
            if (f.Substance == null)
            {
                unknownNative = true;
                estimated = true;
            }
            else if (!f.Substance.HasTransport)
            {
                estimated = true;
            }
        }
        snapshot.TransportEstimated = estimated;
        snapshot.HasUnknownNative = unknownNative;
        snapshot.DensityEstimated = true;
    }

    private static double SpeedOfSound(GasSnapshot snapshot, double temperatureK)
    {
        if (!SubstanceDefinition.Finite(snapshot.MolarMassGmol) || snapshot.MolarMassGmol <= 0)
        {
            return double.NaN;
        }
        double gamma = 1.4;
        if (SubstanceDefinition.Finite(snapshot.CpJMolK) && SubstanceDefinition.Finite(snapshot.CvJMolK) &&
            snapshot.CvJMolK > 0)
        {
            gamma = Math.Max(1.0, snapshot.CpJMolK / snapshot.CvJMolK);
        }
        return Math.Sqrt(gamma * ThermodynamicModel.R * temperatureK / (snapshot.MolarMassGmol / 1000.0));
    }
}
