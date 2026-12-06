#if RGS_SELFTEST
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Il2CppGasSim;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

namespace RealGasSystem;

public sealed partial class RealGasSystemMod
{
    private static int testPhase;
    private static float testAt;
    private static GasSimulation testSim;
    private static GasGrid testGrid;
    private static Generator testGenerator;
    private static int oxygenIndex;
    private static int nitrogenIndex;
    private static StringBuilder testReport;
    private static GasTarget testTarget;
    private static readonly HarmonyLib.Harmony TestHooks = new HarmonyLib.Harmony("rgs.selftest");

    internal static void InstallTestQuitPatch()
    {
        try
        {
            MethodInfo quit = AccessTools.Method(typeof(Application), "Quit", new Type[] { });
            if (quit != null)
            {
                TestHooks.Patch(quit, new HarmonyMethod(typeof(RealGasSystemMod).GetMethod(
                    nameof(BlockQuit), BindingFlags.Static | BindingFlags.NonPublic)));
            }
            MethodInfo quit2 = AccessTools.Method(typeof(Application), "Quit", new Type[] { typeof(int) });
            if (quit2 != null)
            {
                TestHooks.Patch(quit2, new HarmonyMethod(typeof(RealGasSystemMod).GetMethod(
                    nameof(BlockQuit), BindingFlags.Static | BindingFlags.NonPublic)));
            }
            TestLog("quit patch installed");
        }
        catch (Exception ex)
        {
            TestLog("quit patch failed: " + ex.Message);
        }
    }

    private static bool BlockQuit()
    {
        MelonLogger.Msg("[RGS-TEST] Application.Quit blocked");
        return false;
    }

    private static void TestLog(string text)
    {
        MelonLogger.Msg("[RGS-TEST] " + text);
        if (testReport == null)
        {
            testReport = new StringBuilder();
        }
        testReport.AppendLine(text);
    }

    private static void RunSelfTest()
    {
        float now = Time.realtimeSinceStartup;

        if (testPhase == 0)
        {
            testPhase = 1;
            testAt = now + 3f;
            GasComponentIntegration.EnsureContent();
            TestLog("content summary: " + GasComponentIntegration.ContentSummary);
            TestLog("content species: " + (SimContent.Species != null ? SimContent.Species.Length : -1));
            TestLog("content path: " + SimContent.SpeciesPath);
            MainMenu menu = FindOne<MainMenu>();
            if (menu != null)
            {
                try
                {
                    MethodInfo start = AccessTools.Method(typeof(MainMenu), "StartSandbox");
                    start.Invoke(menu, null);
                    TestLog("StartSandbox invoked");
                }
                catch (Exception ex)
                {
                    TestLog("StartSandbox failed: " + ex);
                }
            }
            else
            {
                TestLog("No MainMenu; using current scene");
            }
            return;
        }

        if (testPhase == 1 && now >= testAt)
        {
            testSim = FindOne<GasSimulation>();
            if (testSim == null || testSim.Grid == null)
            {
                testAt = now + 2f;
                return;
            }
            testGrid = testSim.Grid;
            TestLog("sim species=" + testSim.Species.Length + " gridSpecies=" + testGrid.SpeciesCount
                + " reactions=" + testSim.Reactions.Length + " grid=" + testGrid.Width + "x" + testGrid.Height
                + " runInBackground=" + Application.runInBackground + " focused=" + Application.isFocused
                + " frame=" + Time.frameCount);
            TestLog("SimContent species=" + (SimContent.Species != null ? SimContent.Species.Length : -1)
                + " offered=" + SimContent.OfferedCount);

            oxygenIndex = GasComponentIntegration.FindSpeciesIndex(testSim, "Oxygen");
            nitrogenIndex = GasComponentIntegration.FindSpeciesIndex(testSim, "Nitrogen");
            TestLog("oxygenIndex=" + oxygenIndex + " nitrogenIndex=" + nitrogenIndex);

            ValidateDatabase();
            TestThermodynamics();
            TestSearch();
            TestFont();

            if (oxygenIndex < 0)
            {
                TestLog("FAIL: scientific gases are not in the current grid. Restart content was not applied before StartSandbox.");
                Finish();
                return;
            }

            int x = testGrid.Width / 2;
            int y = testGrid.Height / 2;
            testGenerator = new Generator
            {
                x = x,
                y = y,
                species = oxygenIndex,
                radius = 6f,
                rate = 40f,
                temperature = 300f,
                maxPressure = 0f,
                enabled = true,
                scriptId = 0
            };
            testGrid.Generators.Add(testGenerator);
            TestLog("generator added at " + x + "," + y + " species=" + oxygenIndex);
            testPhase = 2;
            testAt = now + 3f;
            return;
        }

        if (testPhase == 2 && now >= testAt)
        {
            float amount = 0f;
            int x = testGenerator.x;
            int y = testGenerator.y;
            for (int yy = y - 8; yy <= y + 8; yy++)
            {
                for (int xx = x - 8; xx <= x + 8; xx++)
                {
                    if (!testGrid.InBounds(xx, yy))
                    {
                        continue;
                    }
                    int cell = testGrid.Index(xx, yy);
                    amount += testGrid.Amount[cell * testGrid.SpeciesCount + oxygenIndex];
                }
            }
            TestLog("oxygen in 17x17 around injector after 3s = " + amount.ToString("0.###"));
            TestLog("oxygen total moles = " + testGrid.TotalMoles().ToString("0.###"));

            GasTarget target;
            bool found = GasComponentIntegration.TryGetTarget(Input, x, y, out target);
            TestLog("target at injector=" + found + " kind=" + (target != null ? target.Kind.ToString() : "null"));

            if (found && target != null)
            {
                testTarget = target;
                GasSnapshot snap = GasComponentIntegration.ReadTarget(testSim, target);
                TestLog("injector snapshot composition=" + snap.Composition.Count
                    + " T=" + snap.TemperatureK.ToString("0.##")
                    + " P=" + snap.PressureSim.ToString("0.##")
                    + " cp=" + snap.CpJMolK.ToString("0.##")
                    + " rho=" + snap.DensityKgM3.ToString("0.####"));

                GasContextMenu.Show(target);
                TestLog("context menu state open=" + GasContextMenu.Open + " kind=" + GasContextMenu.Target.Kind);
                GasInformationPanel.OpenPanel(target);
                TestLog("info panel open=" + GasInformationPanel.Open
                    + " selected=" + (GasInformationPanel.Selected != null ? GasInformationPanel.Selected.Name : "null")
                    + " composition=" + (GasInformationPanel.Snapshot != null ? GasInformationPanel.Snapshot.Composition.Count : -1));
                GasInformationPanel.Close();
                GasContextMenu.Close();

                SubstanceLibraryUI.OpenLibrary(testGenerator);
                TestLog("library open=" + SubstanceLibraryUI.Open
                    + " results=" + GasDatabase.Search(SubstanceLibraryUI.Search, SubstanceLibraryUI.Category).Count
                    + " selected=" + (SubstanceLibraryUI.SelectedSubstance != null ? SubstanceLibraryUI.SelectedSubstance.Name : "null"));
                SubstanceLibraryUI.Close();
            }

            if (nitrogenIndex >= 0)
            {
                bool applied = GasComponentIntegration.ApplyGasToInjector(
                    testSim, testGenerator, GasDatabase.Find("Nitrogen"), Input);
                TestLog("apply nitrogen=" + applied + " generatorSpecies=" + testGenerator.species);
                GasSnapshot injector = GasStateReader.ReadInjector(testSim, testGenerator);
                TestLog("injector after apply composition=" + injector.Composition.Count
                    + " first=" + (injector.Composition.Count > 0 ? injector.Composition[0].Label : "-"));
            }

            TestLog("substances=" + GasDatabase.All.Count
                + " oxidizers=" + GasDatabase.Search("", "Oxidizer").Count
                + " inert=" + GasDatabase.Search("", "Inert").Count
                + " flammable=" + GasDatabase.Search("", "Flammable").Count);

            if (nitrogenIndex >= 0)
            {
                int mx = 48;
                int my = 48;
                if (testGrid.InBounds(mx, my))
                {
                    testGrid.AddGas(mx, my, oxygenIndex, 1f, 300f);
                    testGrid.AddGas(mx, my, nitrogenIndex, 1f, 300f);
                    GasSnapshot mix = GasStateReader.ReadCell(testSim, mx, my);
                    TestLog("mixture at 48,48 components=" + mix.Composition.Count
                        + " M=" + mix.MolarMassGmol.ToString("0.###")
                        + " cp=" + mix.CpJMolK.ToString("0.###")
                        + " mu=" + (mix.ViscosityPaS * 1e6).ToString("0.###")
                        + " k=" + mix.ConductivityWmK.ToString("0.#####")
                        + " rho=" + mix.DensityKgM3.ToString("0.####")
                        + " phase=" + mix.Phase);
                }
            }
            TestLog("screenshot sequence starting");
            testPhase = 20;
            testAt = now + 1f;
            return;
        }

        if (testPhase == 20 && now >= testAt)
        {
            if (testTarget != null)
            {
                Vector2 gui = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                try
                {
                    if (Input != null && Input._renderer != null)
                    {
                        Vector2 cellGui;
                        if (Input._renderer.CellToGui(testTarget.X, testTarget.Y, out cellGui))
                        {
                            gui = cellGui;
                        }
                    }
                }
                catch
                {
                }
                GasContextMenu.ShowAt(testTarget, gui);
                TestLog("screenshot: context menu at " + gui);
            }
            Capture("01_menu");
            testPhase = 21;
            testAt = now + 1.5f;
            return;
        }

        if (testPhase == 21 && now >= testAt)
        {
            GasContextMenu.Close();
            if (testTarget != null)
            {
                GasInformationPanel.OpenPanel(testTarget);
            }
            Capture("02_info");
            testPhase = 22;
            testAt = now + 1.5f;
            return;
        }

        if (testPhase == 22 && now >= testAt)
        {
            GasInformationPanel.Close();
            SubstanceLibraryUI.OpenLibrary(testGenerator);
            Capture("03_library");
            testPhase = 23;
            testAt = now + 1.5f;
            return;
        }

        if (testPhase == 23 && now >= testAt)
        {
            SubstanceLibraryUI.Close();
            Capture("04_sandbox");
            testPhase = 24;
            testAt = now + 1.5f;
            return;
        }

        if (testPhase == 24 && now >= testAt)
        {
            TestLog("screenshot sequence done");
            Finish();
            return;
        }
    }

    private static void Capture(string name)
    {
        string dir = Path.Combine(MelonEnvironment.GameRootDirectory, "UserData", "rgs_shots");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, name + ".png");
        bool ok = RealGasSystemMod.CaptureUi(path);
        TestLog("capture " + name + " ok=" + ok + " path=" + path);
    }
    private static void ValidateDatabase()
    {
        int errors = 0;
        int warnings = 0;
        for (int i = 0; i < GasDatabase.All.Count; i++)
        {
            SubstanceDefinition s = GasDatabase.All[i];
            if (s == null || string.IsNullOrEmpty(s.Name) || string.IsNullOrEmpty(s.Formula) ||
                !(s.MolarMass > 0) || !(s.ReferenceCpJMolK > 0))
            {
                errors++;
                TestLog("VALIDATION ERROR: " + (s != null ? s.Name : "null"));
                continue;
            }
            if (s.HasCritical && (!(s.CriticalTemperatureK > 0) || !(s.CriticalPressureMPa > 0)))
            {
                errors++;
                TestLog("VALIDATION ERROR critical: " + s.Name);
            }
            if (s.HasShomate)
            {
                if (s.ShomateRanges == null || s.ShomateRanges.Length != s.Shomate.Length + 1)
                {
                    errors++;
                    TestLog("VALIDATION ERROR shomate ranges: " + s.Name);
                }
                for (int k = 0; k < s.Shomate.Length; k++)
                {
                    if (s.Shomate[k] == null || s.Shomate[k].Length < 5)
                    {
                        errors++;
                        TestLog("VALIDATION ERROR shomate row: " + s.Name + " " + k);
                    }
                }
            }
            if (!s.HasTransport)
            {
                warnings++;
            }
        }
        TestLog("database validation: errors=" + errors + " missingTransport=" + warnings);
    }

    private static void TestThermodynamics()
    {
        SubstanceDefinition o2 = GasDatabase.Find("Oxygen");
        if (o2 == null)
        {
            TestLog("FAIL: oxygen missing from database");
            return;
        }
        double rho = ThermodynamicModel.Density(o2, 298.15, 101325.0);
        double cp = ThermodynamicModel.Cp(o2, 298.15);
        double mu = ThermodynamicModel.Viscosity(o2, 298.15);
        double k = ThermodynamicModel.Conductivity(o2, 298.15);
        double z = ThermodynamicModel.Compressibility(o2, 298.15, 101325.0);
        double a = ThermodynamicModel.SpeedOfSound(o2, 298.15);
        TestLog("O2 rho=" + rho.ToString("0.####") + " (NIST 1.3088) cp=" + cp.ToString("0.###")
            + " (NIST 29.427) mu=" + (mu * 1e6).ToString("0.###") + " uPa.s (NIST 20.55) k="
            + k.ToString("0.#####") + " (NIST 0.02634) Z=" + z.ToString("0.#####")
            + " a=" + a.ToString("0.#") + " m/s");

        double co2Rho = ThermodynamicModel.Density(GasDatabase.Find("Carbon dioxide"), 298.15, 101325.0);
        double h2Rho = ThermodynamicModel.Density(GasDatabase.Find("Hydrogen"), 298.15, 101325.0);
        TestLog("CO2 rho=" + co2Rho.ToString("0.####") + " (NIST 1.8080) H2 rho=" + h2Rho.ToString("0.#####") + " (NIST 0.08235)");

        double cp400 = ThermodynamicModel.Cp(o2, 400.0);
        double mu400 = ThermodynamicModel.Viscosity(o2, 400.0);
        TestLog("O2 at 400K cp=" + cp400.ToString("0.###") + " (NIST 30.132) mu="
            + (mu400 * 1e6).ToString("0.###") + " uPa.s (NIST 25.839)");

        GasStateReader.ReadCell(testSim, testGrid.Width / 2, testGrid.Height / 2);
        TestLog("state reader OK");
    }

    private static void TestSearch()
    {
        List<SubstanceDefinition> byName = GasDatabase.Search("oxygen", "All");
        List<SubstanceDefinition> byFormula = GasDatabase.Search("O2", "All");
        List<SubstanceDefinition> water = GasDatabase.Search("H2O", "All");
        List<SubstanceDefinition> oxidizers = GasDatabase.Search("", "Oxidizer");
        TestLog("search oxygen=" + byName.Count + " O2=" + byFormula.Count + " H2O=" + water.Count
            + " oxidizers=" + oxidizers.Count);
        if (byName.Count == 0 || byFormula.Count == 0 || water.Count == 0)
        {
            TestLog("FAIL: search by name/formula");
        }
    }

    private static void TestFont()
    {
        try
        {
            Font font = SimSkin.TextFont;
            if (font == null)
            {
                TestLog("font: null");
                return;
            }
            TestLog("font=" + font.name + " subscript2=" + font.HasCharacter('\u2082')
                + " subscript3=" + font.HasCharacter('\u2083')
                + " micro=" + font.HasCharacter('\u00B5')
                + " degree=" + font.HasCharacter('\u00B0')
                + " sup3=" + font.HasCharacter('\u00B3')
                + " middot=" + font.HasCharacter('\u00B7')
                + " approx=" + font.HasCharacter('\u2248'));
        }
        catch (Exception ex)
        {
            TestLog("font test failed: " + ex.Message);
        }
    }

    private static void Finish()    {
        testPhase = 3;
        try
        {
            string path = Path.Combine(MelonEnvironment.GameRootDirectory, "UserData", "rgs_selftest.txt");
            File.WriteAllText(path, testReport != null ? testReport.ToString() : "", new UTF8Encoding(false));
            TestLog("report written: " + path);
        }
        catch (Exception ex)
        {
            TestLog("report write failed: " + ex.Message);
        }
        TestLog("SELFTEST DONE");
    }
}
#endif
