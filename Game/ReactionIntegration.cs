using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Il2CppGasSim;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Appends the real-gas reaction block to Combustor's own sandbox
/// reactions.csv and reloads the native content tables. The game's missions
/// keep their built-in chemistry; only the player sandbox reads this file.
/// </summary>
internal static class ReactionIntegration
{
    private const string Marker = ReactionCatalog.Marker;
    private const int MaxReactions = 200;

    private static bool installed;
    private static float nextAttempt;
    private static string summary = "";
    private static string lastWarning = "";

    internal static string Summary => summary;
    internal static int InstalledCount { get; private set; }
    internal static string ProblemsLog => ProblemsText();

    internal static void EnsureReactions()
    {
        if (installed)
        {
            return;
        }
        float now = Time.realtimeSinceStartup;
        if (now < nextAttempt)
        {
            return;
        }
        nextAttempt = now + 3f;

        try
        {
            if (SimContent.Reactions == null || SimContent.Reactions.Length == 0)
            {
                try
                {
                    SimContent.EnsureLoaded();
                }
                catch
                {
                }
            }

            string path = SimContent.ReactionPath;
            if (string.IsNullOrEmpty(path))
            {
                Wait("reaction path unavailable");
                return;
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(path))
            {
                try
                {
                    SimContent.Reload();
                }
                catch
                {
                }
                if (!File.Exists(path))
                {
                    Wait("reaction file not created yet");
                    return;
                }
            }

            string missing = MissingSpecies();
            if (!string.IsNullOrEmpty(missing))
            {
                Wait("waiting for species " + missing);
                return;
            }

            List<string> balanceErrors = ReactionCatalog.ValidateStoichiometry();
            if (balanceErrors.Count > 0)
            {
                Fail("unbalanced reaction data: " + string.Join("; ", balanceErrors.ToArray()));
                return;
            }

            string text = File.ReadAllText(path);
            text = RepairDuplicateHeader(path, text);
            int markerIndex = text.IndexOf(Marker, StringComparison.Ordinal);
            if (markerIndex >= 0 &&
                text.IndexOf("# catalog-version: " + ReactionCatalog.CatalogVersion,
                    markerIndex, StringComparison.Ordinal) < 0)
            {
                string backup = path + ".rgs-backup";
                if (!File.Exists(backup))
                {
                    File.Copy(path, backup, true);
                }
                string prefix = text.Substring(0, markerIndex);
                string separator = prefix.EndsWith("\n", StringComparison.Ordinal) ? "" : Environment.NewLine;
                File.WriteAllText(path, prefix + separator + ReactionCatalog.BuildCsvBlock() + Environment.NewLine,
                    new UTF8Encoding(false));
                text = File.ReadAllText(path);
                MelonLogger.Msg("Real Gas System: reaction block updated to catalog " +
                                ReactionCatalog.CatalogVersion);
            }
            if (text.IndexOf(Marker, StringComparison.Ordinal) < 0)
            {
                int existing = CountDataRows(text);
                if (existing + ReactionCatalog.Count > MaxReactions)
                {
                    Fail("the reaction file already has " + existing + " steps; the block was not appended");
                    return;
                }

                string backup = path + ".rgs-backup";
                if (!File.Exists(backup))
                {
                    File.Copy(path, backup, true);
                }

                string block = ReactionCatalog.BuildCsvBlock();
                string separator = text.EndsWith("\n", StringComparison.Ordinal) ? "" : Environment.NewLine;
                File.WriteAllText(path, text + separator + block + Environment.NewLine, new UTF8Encoding(false));
                MelonLogger.Msg("Real Gas System: real-gas reactions appended to " + path);
            }

            try
            {
                SimContent.Reload();
            }
            catch (Exception ex)
            {
                Wait("content reload failed: " + ex.Message);
                return;
            }

            int found = CountInstalled();
            if (found == 0)
            {
                string problems = ProblemsText();
                Fail("the content reload did not expose the real-gas reactions" +
                     (string.IsNullOrEmpty(problems) ? "" : ": " + problems));
                return;
            }

            InstalledCount = found;
            ApplyToLiveGrid();
            summary = NativeUi.Tr(
                found + " real-gas reactions loaded",
                found + " reacciones de gases reales cargadas");
            installed = true;
            MelonLogger.Msg("Real Gas System: " + summary + " (total reactions=" +
                            (SimContent.Reactions != null ? SimContent.Reactions.Length : -1) + ")");
            if (found < ReactionCatalog.Count)
            {
                MelonLogger.Warning("Real Gas System: only " + found + " of " + ReactionCatalog.Count +
                                    " real-gas reactions were accepted. " + ProblemsText());
            }
        }
        catch (Exception ex)
        {
            Wait("reaction setup: " + ex.Message);
        }
    }

    internal static void Reset()
    {
        installed = false;
        InstalledCount = 0;
        summary = "";
        nextAttempt = 0f;
    }

    private static void ApplyToLiveGrid()
    {
        GasSimulation sim = RealGasSystemMod.Sim;
        if (sim == null)
        {
            return;
        }
        try
        {
            if (sim.Grid != null)
            {
                sim.Grid.Reactions = SimContent.Reactions;
                sim.Grid.CacheReactions();
            }
            sim._Reactions_k__BackingField = SimContent.Reactions;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System: could not apply reactions to the live grid: " + ex.Message);
        }
    }

    private static string MissingSpecies()
    {
        for (int i = 0; i < ReactionCatalog.All.Length; i++)
        {
            ReactionDefinition reaction = ReactionCatalog.All[i];
            if (!HasSpecies(reaction.ReactantA)) return reaction.ReactantA;
            if (!HasSpecies(reaction.ReactantB)) return reaction.ReactantB;
            if (!HasSpecies(reaction.ProductC)) return reaction.ProductC;
            if (!string.IsNullOrEmpty(reaction.ProductD) && !HasSpecies(reaction.ProductD)) return reaction.ProductD;
            if (!string.IsNullOrEmpty(reaction.Catalyst) && !HasSpecies(reaction.Catalyst)) return reaction.Catalyst;
        }
        return null;
    }

    private static bool HasSpecies(string name)
    {
        Il2CppReferenceArray<SpeciesDef> species = SimContent.Species;
        if (species == null || string.IsNullOrEmpty(name))
        {
            return false;
        }
        for (int i = 0; i < species.Length; i++)
        {
            SpeciesDef definition = species[i];
            if (definition != null && string.Equals(definition.name, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static int CountInstalled()
    {
        Il2CppReferenceArray<ReactionDef> reactions = SimContent.Reactions;
        if (reactions == null)
        {
            return 0;
        }
        int count = 0;
        for (int i = 0; i < reactions.Length; i++)
        {
            ReactionDef reaction = reactions[i];
            if (reaction != null && reaction.name != null &&
                reaction.name.StartsWith("RGS ", StringComparison.Ordinal))
            {
                count++;
            }
        }
        return count;
    }

    private static string RepairDuplicateHeader(string path, string text)
    {
        int marker = text.IndexOf(Marker, StringComparison.Ordinal);
        if (marker < 0)
        {
            return text;
        }
        int header = text.IndexOf("name,enabled,reactantA", marker, StringComparison.Ordinal);
        if (header < 0)
        {
            return text;
        }
        int lineStart = text.LastIndexOf('\n', header);
        lineStart = lineStart < 0 ? 0 : lineStart + 1;
        int lineEnd = text.IndexOf('\n', header);
        int removeLength = lineEnd < 0 ? text.Length - lineStart : lineEnd - lineStart + 1;
        string repaired = text.Remove(lineStart, removeLength);
        try
        {
            File.WriteAllText(path, repaired, new UTF8Encoding(false));
            MelonLogger.Msg("Real Gas System: removed a duplicated reaction header from the managed block");
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System: could not repair the reaction header: " + ex.Message);
        }
        return repaired;
    }

    private static int CountDataRows(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }
        int rows = 0;
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }
            rows++;
        }
        // The header row is not a reaction.
        return Math.Max(0, rows - 1);
    }

    private static string ProblemsText()
    {
        try
        {
            Il2CppSystem.Collections.Generic.List<string> problems = SimContent._problems;
            if (problems == null || problems.Count == 0)
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < problems.Count; i++)
            {
                string problem = problems[i];
                if (string.IsNullOrEmpty(problem))
                {
                    continue;
                }
                if (sb.Length > 0)
                {
                    sb.Append(" | ");
                }
                sb.Append(problem);
            }
            return sb.ToString();
        }
        catch
        {
            return "";
        }
    }

    private static void Wait(string message)
    {
        summary = message;
        if (!string.Equals(lastWarning, message, StringComparison.Ordinal))
        {
            lastWarning = message;
            MelonLogger.Msg("Real Gas System: " + message);
        }
    }

    private static void Fail(string message)
    {
        summary = message;
        if (!string.Equals(lastWarning, message, StringComparison.Ordinal))
        {
            lastWarning = message;
            MelonLogger.Warning("Real Gas System: " + message);
        }
    }
}
