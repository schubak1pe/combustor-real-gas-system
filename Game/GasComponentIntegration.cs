using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Il2CppGasSim;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace RealGasSystem;

internal enum GasTargetKind
{
    Cell,
    Injector,
    Valve,
    Filter,
    Gate,
    Turbine,
    Piston,
    Igniter
}

internal sealed class GasTarget
{
    internal GasTargetKind Kind;
    internal int X;
    internal int Y;

    internal Generator Injector;
    internal Valve Valve;
    internal Filter Filter;
    internal OneWayGate Gate;
    internal Turbine Turbine;
    internal Piston Piston;
    internal Igniter Igniter;

    internal string Title;
    internal string Subtitle;

    internal bool IsPart => Kind != GasTargetKind.Cell;

    internal string KindLabel
    {
        get
        {
            switch (Kind)
            {
                case GasTargetKind.Injector: return NativeUi.Tr("INJECTOR", "INYECTOR");
                case GasTargetKind.Valve: return NativeUi.Tr("VALVE", "V\u00C1LVULA");
                case GasTargetKind.Filter: return NativeUi.Tr("FILTER", "FILTRO");
                case GasTargetKind.Gate: return NativeUi.Tr("ONE-WAY GATE", "COMPUERTA UNIDIRECCIONAL");
                case GasTargetKind.Turbine: return NativeUi.Tr("TURBINE", "TURBINA");
                case GasTargetKind.Piston: return NativeUi.Tr("PISTON", "PIST\u00D3N");
                case GasTargetKind.Igniter: return NativeUi.Tr("IGNITER", "ENCENDEDOR");
                default: return NativeUi.Tr("GAS CELL", "CELDA DE GAS");
            }
        }
    }
}

/// <summary>
/// Bridges the mod to the existing Combustor component system. It only reads
/// public game state and calls public device methods; it does not replace any
/// native component or solver path.
/// </summary>
internal static class GasComponentIntegration
{
    private const string ContentMarker = "# --- REAL GAS SYSTEM (managed block, do not edit by hand) ---";
    private static bool contentChecked;
    private static float nextContentAttempt;
    private static string contentSummary = "";

    internal static string ContentSummary => contentSummary;

    internal static bool TryGetTarget(GasSimInput input, out GasTarget target)
    {
        target = null;
        if (input == null || input._sim == null || input._sim.Grid == null)
        {
            return false;
        }

        int x;
        int y;
        if (!TryPointerCell(input, out x, out y))
        {
            return false;
        }
        return TryGetTarget(input, x, y, out target);
    }

    internal static bool TryGetTarget(GasSimInput input, int x, int y, out GasTarget target)
    {
        target = null;
        if (input == null || input._sim == null || input._sim.Grid == null)
        {
            return false;
        }
        GasGrid grid = input._sim.Grid;
        if (!grid.InBounds(x, y))
        {
            return false;
        }

        try
        {
            Generator generator = input.GeneratorAt(x, y);
            if (generator != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Injector,
                    X = x,
                    Y = y,
                    Injector = generator,
                    Title = NativeUi.Tr("INJECTOR INFORMATION", "INFORMACI\u00D3N DEL INYECTOR"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            Valve valve = input.ValveAt(x, y);
            if (valve != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Valve,
                    X = x,
                    Y = y,
                    Valve = valve,
                    Title = NativeUi.Tr("VALVE INFORMATION", "INFORMACI\u00D3N DE LA V\u00C1LVULA"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            Filter filter = input.FilterAt(x, y);
            if (filter != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Filter,
                    X = x,
                    Y = y,
                    Filter = filter,
                    Title = NativeUi.Tr("FILTER INFORMATION", "INFORMACI\u00D3N DEL FILTRO"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            OneWayGate gate = input.OneWayAt(x, y);
            if (gate != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Gate,
                    X = x,
                    Y = y,
                    Gate = gate,
                    Title = NativeUi.Tr("GATE INFORMATION", "INFORMACI\u00D3N DE LA COMPUERTA"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            Turbine turbine = input.TurbineAt(x, y);
            if (turbine != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Turbine,
                    X = x,
                    Y = y,
                    Turbine = turbine,
                    Title = NativeUi.Tr("TURBINE INFORMATION", "INFORMACI\u00D3N DE LA TURBINA"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            Piston piston = input.PistonAt(x, y);
            if (piston != null)
            {
                target = new GasTarget
                {
                    Kind = GasTargetKind.Piston,
                    X = x,
                    Y = y,
                    Piston = piston,
                    Title = NativeUi.Tr("PISTON INFORMATION", "INFORMACI\u00D3N DEL PIST\u00D3N"),
                    Subtitle = CellText(x, y)
                };
                return true;
            }
        }
        catch
        {
        }

        try
        {
            if (grid.Igniters != null)
            {
                for (int i = 0; i < grid.Igniters.Count; i++)
                {
                    Igniter igniter = grid.Igniters[i];
                    if (igniter == null)
                    {
                        continue;
                    }
                    double dx = x - igniter.x;
                    double dy = y - igniter.y;
                    double radius = Math.Max(1.0, igniter.radius);
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        target = new GasTarget
                        {
                            Kind = GasTargetKind.Igniter,
                            X = x,
                            Y = y,
                            Igniter = igniter,
                            Title = NativeUi.Tr("IGNITER INFORMATION", "INFORMACI\u00D3N DEL ENCENDEDOR"),
                            Subtitle = CellText(x, y)
                        };
                        return true;
                    }
                }
            }
        }
        catch
        {
        }

        if (HasGas(grid, x, y))
        {
            target = new GasTarget
            {
                Kind = GasTargetKind.Cell,
                X = x,
                Y = y,
                Title = NativeUi.Tr("GAS INFORMATION", "INFORMACI\u00D3N DEL GAS"),
                Subtitle = CellText(x, y)
            };
            return true;
        }

        return false;
    }

    internal static GasSnapshot ReadTarget(GasSimulation simulation, GasTarget target)
    {
        if (simulation == null || target == null)
        {
            return new GasSnapshot();
        }
        switch (target.Kind)
        {
            case GasTargetKind.Injector:
                return GasStateReader.ReadInjector(simulation, target.Injector);
            case GasTargetKind.Valve:
                return ReadDeviceCell(simulation, target.Valve != null ? target.Valve.x : target.X,
                    target.Valve != null ? target.Valve.y : target.Y);
            case GasTargetKind.Filter:
                return ReadDeviceCell(simulation, target.Filter != null ? target.Filter.x : target.X,
                    target.Filter != null ? target.Filter.y : target.Y);
            case GasTargetKind.Gate:
                return ReadDeviceCell(simulation, target.Gate != null ? target.Gate.x : target.X,
                    target.Gate != null ? target.Gate.y : target.Y);
            case GasTargetKind.Turbine:
                return ReadDeviceCell(simulation, target.Turbine != null ? target.Turbine.x : target.X,
                    target.Turbine != null ? target.Turbine.y : target.Y);
            case GasTargetKind.Piston:
                return ReadDeviceCell(simulation, target.Piston != null ? target.Piston.x : target.X,
                    target.Piston != null ? target.Piston.y : target.Y);
            case GasTargetKind.Igniter:
                return ReadDeviceCell(simulation, target.Igniter != null ? target.Igniter.x : target.X,
                    target.Igniter != null ? target.Igniter.y : target.Y);
            default:
                return GasStateReader.ReadCell(simulation, target.X, target.Y);
        }
    }

    internal static bool RemoveTarget(GasSimInput input, GasTarget target)
    {
        if (input == null || target == null || !target.IsPart)
        {
            return false;
        }
        try
        {
            switch (target.Kind)
            {
                case GasTargetKind.Injector:
                    input.RemoveGenerator(target.X, target.Y);
                    return true;
                case GasTargetKind.Valve:
                    input.RemoveValve(target.X, target.Y);
                    return true;
                case GasTargetKind.Filter:
                    input.RemoveFilter(target.X, target.Y);
                    return true;
                case GasTargetKind.Gate:
                    input.RemoveOneWay(target.X, target.Y);
                    return true;
                case GasTargetKind.Turbine:
                    input.RemoveTurbine(target.X, target.Y);
                    return true;
                case GasTargetKind.Piston:
                    input.RemovePiston(target.X, target.Y);
                    return true;
                case GasTargetKind.Igniter:
                    input.RemoveIgniter(target.X, target.Y);
                    return true;
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System remove: " + ex.Message);
        }
        return false;
    }

    internal static int FindSpeciesIndex(GasSimulation simulation, string name)
    {
        if (simulation == null || simulation.Species == null || string.IsNullOrEmpty(name))
        {
            return -1;
        }
        string wanted = GasDatabase.Normalize(name);
        for (int i = 0; i < simulation.Species.Length; i++)
        {
            SpeciesDef definition = simulation.Species[i];
            if (definition == null)
            {
                continue;
            }
            string candidate = null;
            try
            {
                candidate = definition.DisplayName;
            }
            catch
            {
            }
            if (string.IsNullOrEmpty(candidate))
            {
                candidate = definition.name;
            }
            if (GasDatabase.Normalize(candidate) == wanted || GasDatabase.Normalize(definition.name) == wanted)
            {
                return i;
            }
        }
        return -1;
    }

    internal static bool ApplyGasToInjector(GasSimulation simulation, Generator generator, SubstanceDefinition substance, GasSimInput input)
    {
        if (simulation == null || generator == null || substance == null)
        {
            return false;
        }
        int index = FindSpeciesIndex(simulation, substance.Name);
        if (index < 0)
        {
            MelonLogger.Warning("Real Gas System: '" + substance.Name + "' is not in the current grid species list. Restart the sandbox once after installing the mod.");
            return false;
        }
        generator.species = index;
        if (input != null)
        {
            try
            {
                input.selectedSpecies = index;
            }
            catch
            {
            }
        }
        return true;
    }

    internal static bool SelectForNextInjector(GasSimulation simulation, GasSimInput input, SubstanceDefinition substance)
    {
        if (simulation == null || input == null || substance == null)
        {
            return false;
        }
        int index = FindSpeciesIndex(simulation, substance.Name);
        if (index < 0)
        {
            return false;
        }
        try
        {
            input.selectedSpecies = index;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Adds the scientific gas rows to Combustor's own sandbox content file.
    /// The 29 built-in rows are never moved or rewritten; the block is appended
    /// after them and is ignored by the parser, exactly like any other CSV row.
    /// </summary>
    internal static void EnsureContent()
    {
        if (contentChecked)
        {
            return;
        }
        float now = Time.realtimeSinceStartup;
        if (now < nextContentAttempt)
        {
            return;
        }
        nextContentAttempt = now + 2f;

        try
        {
            if (SimContent.Species == null)
            {
                try
                {
                    SimContent.EnsureLoaded();
                }
                catch
                {
                }
            }

            string path = SimContent.SpeciesPath;
            if (string.IsNullOrEmpty(path))
            {
                contentSummary = "Content path unavailable.";
                return;
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(path))
            {
                string builtIn = null;
                try
                {
                    builtIn = SimContent.WriteSpeciesCsv(SimContent.Species);
                }
                catch
                {
                }
                if (string.IsNullOrEmpty(builtIn))
                {
                    contentSummary = "Combustor has not created its content file yet.";
                    return;
                }
                File.WriteAllText(path, builtIn, new UTF8Encoding(false));
            }

            string text = File.ReadAllText(path);
            if (text.IndexOf(ContentMarker, StringComparison.Ordinal) < 0)
            {
                int existing = CountDataRows(text);
                if (existing + 30 > 63)
                {
                    contentSummary = NativeUi.Tr(
                        "not enough gas slots for the scientific set",
                        "no hay suficientes espacios de gas para el conjunto cient\u00EDfico");
                    MelonLogger.Warning("Real Gas System: the content file already has " + existing +
                                        " gases; adding 30 more would exceed the game's 63-gas limit. The block was not appended.");
                    contentChecked = true;
                    return;
                }

                string backup = path + ".rgs-backup";
                if (!File.Exists(backup))
                {
                    File.Copy(path, backup, true);
                }

                string block = File.ReadAllText(ContentFileInData());
                string separator = text.EndsWith("\n", StringComparison.Ordinal) ? "" : Environment.NewLine;
                File.WriteAllText(path, text + separator + block + Environment.NewLine, new UTF8Encoding(false));
                MelonLogger.Msg("Real Gas System: scientific gases appended to " + path);
            }

            try
            {
                SimContent.Reload();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("Real Gas System content reload: " + ex.Message);
            }

            int count = 0;
            if (SimContent.Species != null)
            {
                for (int i = 0; i < SimContent.Species.Length; i++)
                {
                    SpeciesDef definition = SimContent.Species[i];
                    if (definition != null && GasDatabase.Find(definition.name) != null)
                    {
                        count++;
                    }
                }
            }
            contentSummary = count > 0
                ? count + " " + NativeUi.Tr("scientific gases loaded", "gases cient\u00EDficos cargados")
                : NativeUi.Tr("scientific gas content unavailable", "contenido cient\u00EDfico no disponible");
            MelonLogger.Msg("Real Gas System: " + contentSummary + " (species=" +
                            (SimContent.Species != null ? SimContent.Species.Length : -1) + ")");
            contentChecked = true;
        }
        catch (Exception ex)
        {
            contentSummary = NativeUi.Tr("scientific gas content unavailable", "contenido cient\u00EDfico no disponible");
            MelonLogger.Warning("Real Gas System content setup: " + ex);
        }
    }

    internal static void ResetContentCheck()
    {
        contentChecked = false;
        ReactionIntegration.Reset();
    }

    private static string ContentFileInData()
    {
        string assembly = typeof(GasComponentIntegration).Assembly.Location;
        string directory = Path.GetDirectoryName(assembly) ?? "";
        string candidate = Path.Combine(directory, "RealGasSystem", "chemicals-rgs.csv");
        if (File.Exists(candidate))
        {
            return candidate;
        }
        candidate = Path.Combine(directory, "RealGasSystem.chemicals.csv");
        if (File.Exists(candidate))
        {
            return candidate;
        }
        candidate = Path.Combine(directory, "chemicals-rgs.csv");
        if (File.Exists(candidate))
        {
            return candidate;
        }
        // Fallback for a single-DLL install: the block is embedded as a resource.
        using (Stream stream = typeof(GasComponentIntegration).Assembly.GetManifestResourceStream("RealGasSystem.chemicals-rgs.csv"))
        {
            if (stream != null)
            {
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string temp = Path.Combine(Path.GetTempPath(), "rgs-chemicals-" + Guid.NewGuid().ToString("N") + ".csv");
                    File.WriteAllText(temp, reader.ReadToEnd(), new UTF8Encoding(false));
                    return temp;
                }
            }
        }
        throw new FileNotFoundException("chemicals-rgs.csv was not bundled with Real Gas System.");
    }

    private static GasSnapshot ReadDeviceCell(GasSimulation simulation, int x, int y)
    {
        if (simulation == null || simulation.Grid == null)
        {
            return new GasSnapshot();
        }
        GasGrid grid = simulation.Grid;
        if (!grid.InBounds(x, y))
        {
            return GasStateReader.ReadCell(simulation, x, y);
        }
        if (HasGas(grid, x, y))
        {
            return GasStateReader.ReadCell(simulation, x, y);
        }

        int[] dx = { 1, -1, 0, 0, 1, -1, 1, -1 };
        int[] dy = { 0, 0, 1, -1, 1, 1, -1, -1 };
        for (int i = 0; i < dx.Length; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            if (grid.InBounds(nx, ny) && HasGas(grid, nx, ny))
            {
                return GasStateReader.ReadCell(simulation, nx, ny);
            }
        }
        return GasStateReader.ReadCell(simulation, x, y);
    }

    private static bool HasGas(GasGrid grid, int x, int y)
    {
        if (grid == null || !grid.InBounds(x, y))
        {
            return false;
        }
        int cell = grid.Index(x, y);
        double moles = grid.Moles[cell];
        if (SubstanceDefinition.Finite(moles) && moles > 1e-6)
        {
            return true;
        }
        int speciesCount = grid.SpeciesCount;
        int start = cell * speciesCount;
        for (int s = 0; s < speciesCount; s++)
        {
            int index = start + s;
            if (index >= 0 && index < grid.Amount.Length)
            {
                double amount = grid.Amount[index];
                if (SubstanceDefinition.Finite(amount) && amount > 1e-6)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool TryPointerCell(GasSimInput input, out int x, out int y)
    {
        x = 0;
        y = 0;
        try
        {
            if (input.HoverValid)
            {
                x = input.HoverX;
                y = input.HoverY;
                return true;
            }
        }
        catch
        {
        }

        try
        {
            if (input._renderer != null && input._renderer.Cam != null)
            {
                Vector2 screen = SimInputAdapter.MousePosition;
                Vector3 world = input._renderer.Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
                if (input._renderer.WorldToCell(world, out x, out y))
                {
                    return true;
                }
            }
        }
        catch
        {
        }
        return false;
    }

    private static string CellText(int x, int y)
    {
        return "x " + x + "  \u00B7  y " + y;
    }

    private static int CountDataRows(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }
        int rows = 0;
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }
            if (line.StartsWith("name,", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            rows++;
        }
        return rows;
    }
}
