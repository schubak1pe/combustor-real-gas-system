using System;
using System.Collections.Generic;
using Il2CppGasSim;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Integrated substance library opened by the native "+ GAS" button. Search,
/// category filters, scientific details and add-to-injector all stay inside the
/// game window and use Combustor's own skin.
/// </summary>
internal static class SubstanceLibraryUI
{
    internal static bool Open;
    internal static Generator TargetInjector;
    internal static string Search = "";
    internal static string Category = "All";
    internal static int SelectedIndex;
    internal static Vector2 ListScroll;
    internal static Vector2 DetailScroll;

    private static List<SubstanceDefinition> results = new List<SubstanceDefinition>();
    private static bool focusSearch;

    internal static SubstanceDefinition SelectedSubstance
    {
        get
        {
            if (results.Count == 0)
            {
                return null;
            }
            SelectedIndex = Mathf.Clamp(SelectedIndex, 0, results.Count - 1);
            return results[SelectedIndex];
        }
    }

    internal static void OpenLibrary(Generator injector)
    {
        TargetInjector = injector;
        Open = true;
        Search = "";
        Category = "All";
        SelectedIndex = 0;
        ListScroll = Vector2.zero;
        DetailScroll = Vector2.zero;
        focusSearch = true;
        Rebuild();

        if (injector != null && RealGasSystemMod.Sim != null && RealGasSystemMod.Sim.Grid != null)
        {
            GasGrid grid = RealGasSystemMod.Sim.Grid;
            if (injector.species >= 0 && injector.species < grid.SpeciesCount)
            {
                SpeciesDef definition = grid.Species[injector.species];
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
                SubstanceDefinition current = GasDatabase.Find(name);
                if (current != null)
                {
                    int index = results.IndexOf(current);
                    if (index >= 0)
                    {
                        SelectedIndex = index;
                    }
                }
            }
        }
    }

    internal static void Close()
    {
        Open = false;
        TargetInjector = null;
        results.Clear();
    }

    internal static void Draw()
    {
        if (!Open)
        {
            return;
        }

        NativeUi.Ensure(RealGasSystemMod.Hud);
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
        {
            if (GUI.GetNameOfFocusedControl() == "RGS_Search" && Search.Length > 0)
            {
                Search = "";
                Rebuild();
            }
            else
            {
                Close();
            }
            ev.Use();
            return;
        }

        float width = Mathf.Min(820f, Screen.width - 20f);
        float height = Mathf.Min(700f, Screen.height - 20f);
        Rect window = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        NativeUi.DrawBackdrop();
        bool close;
        NativeUi.DrawWindow(
            window,
            NativeUi.Tr("SUBSTANCE LIBRARY", "BIBLIOTECA DE SUSTANCIAS"),
            GasComponentIntegration.ContentSummary,
            out close);
        if (close)
        {
            Close();
            return;
        }

        Rect content = NativeUi.ContentRect(window);
        GUILayout.BeginArea(content);

        DrawSearchRow();
        NativeUi.Divider();

        float bodyHeight = Mathf.Max(120f, content.height - 108f);
        GUILayout.BeginHorizontal();

        GUILayout.BeginVertical(GUILayout.Width(Mathf.Min(320f, content.width * 0.42f)));
        ListScroll = GUILayout.BeginScrollView(ListScroll, GUILayout.Height(bodyHeight));
        DrawList();
        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        GUILayout.Space(10f);

        GUILayout.BeginVertical();
        DetailScroll = GUILayout.BeginScrollView(DetailScroll, GUILayout.Height(bodyHeight - 38f));
        DrawDetails();
        GUILayout.EndScrollView();
        DrawActionButton();
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private static void DrawSearchRow()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(NativeUi.Tr("Search", "Buscar"), NativeUi.Label, GUILayout.Width(52f));
        GUI.SetNextControlName("RGS_Search");
        string next = GUILayout.TextField(Search ?? "", 64, NativeUi.TextField, GUILayout.Width(300f), GUILayout.Height(22f));
        if (next != Search)
        {
            Search = next;
            Rebuild();
        }
        if (focusSearch)
        {
            focusSearch = false;
            GUI.FocusControl("RGS_Search");
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label(results.Count.ToString(), NativeUi.SmallRight, GUILayout.Width(34f));
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        for (int i = 0; i < GasDatabase.Categories.Length; i++)
        {
            string category = GasDatabase.Categories[i];
            Color old = GUI.backgroundColor;
            if (Category == category)
            {
                GUI.backgroundColor = new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.85f);
            }
            string label = category == "All"
                ? NativeUi.Tr("All", "Todos")
                : CategoryLabel(category);
            if (GUILayout.Button(label, NativeUi.Button, GUILayout.Height(21f), GUILayout.Width(80f)))
            {
                Category = category;
                Rebuild();
            }
            GUI.backgroundColor = old;
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        if (Event.current != null && Event.current.type == EventType.KeyDown &&
            GUI.GetNameOfFocusedControl() == "RGS_Search")
        {
            if (Event.current.keyCode == KeyCode.DownArrow)
            {
                SelectedIndex = Mathf.Min(results.Count - 1, SelectedIndex + 1);
                Event.current.Use();
            }
            else if (Event.current.keyCode == KeyCode.UpArrow)
            {
                SelectedIndex = Mathf.Max(0, SelectedIndex - 1);
                Event.current.Use();
            }
            else if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
            {
                if (results.Count > 0)
                {
                    ApplySelected();
                }
                Event.current.Use();
            }
        }
    }

    private static void DrawList()
    {
        if (results.Count == 0)
        {
            NativeUi.Hint(NativeUi.Tr("No substances match this search.", "Ninguna sustancia coincide con la b\u00FAsqueda."));
            return;
        }

        for (int i = 0; i < results.Count; i++)
        {
            SubstanceDefinition s = results[i];
            bool selected = i == SelectedIndex;
            GUILayout.BeginHorizontal(GUILayout.Height(24f));
            Rect chip = GUILayoutUtility.GetRect(10f, 10f, GUILayout.Width(10f), GUILayout.Height(10f));
            NativeUi.DrawSolid(chip, s.Color);

            Color old = GUI.backgroundColor;
            if (selected)
            {
                GUI.backgroundColor = new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.80f);
            }
            if (GUILayout.Button(s.Name, NativeUi.ButtonLeft, GUILayout.Height(22f), GUILayout.ExpandWidth(true)))
            {
                SelectedIndex = i;
                DetailScroll = Vector2.zero;
            }
            GUI.backgroundColor = old;

            GUILayout.Label(s.FormulaDisplay, NativeUi.SmallRight, GUILayout.Width(58f));
            GUILayout.EndHorizontal();
        }
    }

    private static void DrawDetails()
    {
        SubstanceDefinition s = SelectedSubstance;
        if (s == null)
        {
            NativeUi.Hint(NativeUi.Tr("Select a substance.", "Selecciona una sustancia."));
            return;
        }

        GUILayout.BeginHorizontal();
        Color old = GUI.contentColor;
        GUI.contentColor = s.Color;
        GUILayout.Label(s.Name + "  " + s.FormulaDisplay, NativeUi.TitleSmall);
        GUI.contentColor = old;
        GUILayout.FlexibleSpace();
        GUILayout.Label(s.CategoryDisplay, NativeUi.SmallRight, GUILayout.Width(100f));
        GUILayout.EndHorizontal();
        NativeUi.Hint(s.Description);

        NativeUi.Section(NativeUi.Tr("REFERENCE DATA", "DATOS DE REFERENCIA"));
        NativeUi.Row(NativeUi.Tr("Molar mass", "Masa molar"), NativeUi.Unit(s.MolarMass, "g/mol", 4));
        NativeUi.Row("CAS", s.Cas);
        NativeUi.Row(NativeUi.Tr("Reference conditions", "Condiciones de referencia"),
            NativeUi.Format(s.ReferenceTemperatureK, 2) + " K, " + NativeUi.Format(s.ReferencePressurePa / 1000.0, 3) + " kPa");
        NativeUi.Row(NativeUi.Tr("Density", "Densidad"), NativeUi.Unit(s.ReferenceDensityKgM3, "kg/m\u00B3", 4));
        NativeUi.Row("Cp", NativeUi.Unit(s.ReferenceCpJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row("Cv", NativeUi.Unit(s.ReferenceCvJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row(NativeUi.Tr("Viscosity", "Viscosidad"),
            s.ReferenceViscosityPaS > 0 ? NativeUi.Unit(s.ReferenceViscosityPaS * 1e6, "\u00B5Pa\u00B7s", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Thermal conductivity", "Conductividad t\u00E9rmica"),
            s.ReferenceConductivityWmK > 0 ? NativeUi.Unit(s.ReferenceConductivityWmK, "W/(m\u00B7K)", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Phase at reference", "Fase de referencia"), s.ReferencePhase ?? "-");

        NativeUi.Section(NativeUi.Tr("CRITICAL POINT", "PUNTO CR\u00CDTICO"));
        NativeUi.Row("Tc", s.HasCritical ? NativeUi.Unit(s.CriticalTemperatureK, "K", 2) : "-");
        NativeUi.Row("Pc", s.HasCritical ? NativeUi.Unit(s.CriticalPressureMPa, "MPa", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Critical density", "Densidad cr\u00EDtica"),
            SubstanceDefinition.Finite(s.CriticalDensityKgM3) ? NativeUi.Unit(s.CriticalDensityKgM3, "kg/m\u00B3", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Acentric factor", "Factor ac\u00E9ntrico"),
            SubstanceDefinition.Finite(s.AcentricFactor) ? NativeUi.Format(s.AcentricFactor, 4) : "-");
        NativeUi.Row(NativeUi.Tr("Normal boiling point", "Punto de ebullici\u00F3n normal"),
            SubstanceDefinition.Finite(s.NormalBoilingK) ? NativeUi.Unit(s.NormalBoilingK, "K", 2) : "-");

        NativeUi.Section(NativeUi.Tr("EVALUATED AT 298.15 K", "EVALUADO A 298.15 K"));
        double cp = ThermodynamicModel.Cp(s, 298.15);
        double mu = ThermodynamicModel.Viscosity(s, 298.15);
        double k = ThermodynamicModel.Conductivity(s, 298.15);
        double z = ThermodynamicModel.Compressibility(s, 298.15, 101325.0);
        double rho = ThermodynamicModel.Density(s, 298.15, 101325.0);
        NativeUi.Row("Cp(T)", NativeUi.Unit(cp, "J/(mol\u00B7K)", 2));
        NativeUi.Row("\u00B5(T)", mu > 0 ? NativeUi.Unit(mu * 1e6, "\u00B5Pa\u00B7s", 2) : "-");
        NativeUi.Row("k(T)", k > 0 ? NativeUi.Unit(k, "W/(m\u00B7K)", 4) : "-");
        NativeUi.Row("Z", NativeUi.Format(z, 4));
        NativeUi.Row("\u03C1(T,P)", rho > 0 ? NativeUi.Unit(rho, "kg/m\u00B3", 4) : "-");

        NativeUi.Section(NativeUi.Tr("SAFETY", "SEGURIDAD"));
        NativeUi.Row(NativeUi.Tr("Classification", "Clasificaci\u00F3n"), s.HazardClass, s.Oxidizer ? NativeUi.Warn : NativeUi.Ink);
        NativeUi.Row("GHS", s.Ghs);
        NativeUi.Row("NFPA 704", s.Nfpa);

        NativeUi.Section(NativeUi.Tr("SOURCE", "FUENTE"));
        NativeUi.Hint(s.SourceSummary);
        if (!string.IsNullOrEmpty(s.Notes))
        {
            NativeUi.Hint(s.Notes);
        }
        NativeUi.Hint(NativeUi.Tr(
            "Reactive in the sandbox: 28 real-gas steps are active in the game's Reactions view. Missions keep Combustor's built-in chemistry.",
            "Reactivo en el sandbox: 28 pasos de gases reales están activos en la vista de Reacciones del juego. Las misiones mantienen la química nativa de Combustor."));
    }

    private static void DrawActionButton()
    {
        SubstanceDefinition s = SelectedSubstance;
        bool hasTarget = TargetInjector != null;
        string label = hasTarget
            ? NativeUi.Tr("+ ADD TO INJECTOR", "+ A\u00D1ADIR AL INYECTOR")
            : NativeUi.Tr("USE FOR NEXT INJECTOR", "USAR EN EL PR\u00D3XIMO INYECTOR");
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.85f);
        bool clicked = GUILayout.Button(label, NativeUi.Button, GUILayout.Height(28f));
        GUI.backgroundColor = old;
        if (clicked)
        {
            ApplySelected();
        }
    }

    private static void ApplySelected()
    {
        SubstanceDefinition s = SelectedSubstance;
        if (s == null)
        {
            return;
        }
        GasSimulation sim = RealGasSystemMod.Sim;
        GasSimInput input = RealGasSystemMod.Input;
        if (sim == null)
        {
            NativeUi.Toast(NativeUi.Tr("No sandbox is loaded.", "No hay sandbox cargado."));
            return;
        }

        bool ok;
        if (TargetInjector != null)
        {
            ok = GasComponentIntegration.ApplyGasToInjector(sim, TargetInjector, s, input);
        }
        else
        {
            ok = GasComponentIntegration.SelectForNextInjector(sim, input, s);
        }

        if (ok)
        {
            NativeUi.Toast(TargetInjector != null
                ? string.Format(NativeUi.Tr("{0} added to the injector.", "{0} a\u00F1adido al inyector."), s.Name)
                : string.Format(NativeUi.Tr("{0} selected for the next injector.", "{0} seleccionado para el pr\u00F3ximo inyector."), s.Name),
                4f);
            Close();
        }
        else
        {
            NativeUi.Toast(NativeUi.Tr(
                "This gas is not loaded in the current sandbox. Restart the sandbox once after installing the mod.",
                "Este gas no est\u00E1 cargado en el sandbox actual. Reinicia el sandbox una vez tras instalar el mod."),
                6f);
        }
    }

    private static void Rebuild()
    {
        results = GasDatabase.Search(Search, Category);
        SelectedIndex = Mathf.Clamp(SelectedIndex, 0, Math.Max(0, results.Count - 1));
        DetailScroll = Vector2.zero;
    }

    private static string CategoryLabel(string category)
    {
        switch (category)
        {
            case "Oxidizer": return NativeUi.Tr("Oxidizers", "Comburentes");
            case "Inert": return NativeUi.Tr("Inert", "Inertes");
            case "Flammable": return NativeUi.Tr("Flammable", "Inflamables");
            case "Compound": return NativeUi.Tr("Compounds", "Compuestos");
            case "Vapour": return NativeUi.Tr("Vapours", "Vapores");
            case "Reactive": return NativeUi.Tr("Reactive", "Reactivos");
            default: return category;
        }
    }
}
