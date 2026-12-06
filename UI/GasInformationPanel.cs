using System;
using System.Collections.Generic;
using Il2CppGasSim;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Native-styled information panel. It shows both the game's live continuum
/// state and the scientific record, with explicit labels for estimates.
/// </summary>
internal static class GasInformationPanel
{
    internal static bool Open;
    internal static GasTarget Target;
    internal static SubstanceDefinition Selected;
    internal static GasSnapshot Snapshot;
    internal static Vector2 Scroll;

    private static float nextRefresh;

    internal static void OpenPanel(GasTarget target)
    {
        Target = target;
        Open = target != null;
        Scroll = Vector2.zero;
        Snapshot = null;
        Selected = null;
        nextRefresh = 0f;
        Refresh(true);
    }

    internal static void Close()
    {
        Open = false;
        Target = null;
        Selected = null;
        Snapshot = null;
    }

    internal static void Refresh(bool force)
    {
        if (!Open || Target == null)
        {
            return;
        }
        float now = Time.realtimeSinceStartup;
        if (!force && now < nextRefresh)
        {
            return;
        }
        nextRefresh = now + 0.15f;
        try
        {
            Snapshot = GasComponentIntegration.ReadTarget(RealGasSystemMod.Sim, Target);
        }
        catch (Exception ex)
        {
            Snapshot = new GasSnapshot();
            Snapshot.Note = "Unable to read this component: " + ex.Message;
        }
        if (Selected == null || !Contains(Selected))
        {
            Selected = Snapshot != null ? Snapshot.Dominant : null;
        }
    }

    internal static void Draw()
    {
        if (!Open || Target == null)
        {
            return;
        }

        NativeUi.Ensure(RealGasSystemMod.Hud);
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
        {
            Close();
            ev.Use();
            return;
        }

        Refresh(false);

        float width = Mathf.Min(640f, Screen.width - 20f);
        float height = Mathf.Min(700f, Screen.height - 20f);
        Rect window = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        NativeUi.DrawBackdrop();
        bool close;
        NativeUi.DrawWindow(window, Target.Title, Target.Subtitle, out close);
        if (close)
        {
            Close();
            return;
        }

        Rect content = NativeUi.ContentRect(window);
        GUILayout.BeginArea(content);
        Scroll = GUILayout.BeginScrollView(Scroll);

        DrawLiveState();
        if (Target.Kind == GasTargetKind.Injector && Target.Injector != null)
        {
            GUILayout.Space(6f);
            if (GUILayout.Button("+ GAS", NativeUi.Button, GUILayout.Height(26f)))
            {
                SubstanceLibraryUI.OpenLibrary(Target.Injector);
                Close();
                return;
            }
            NativeUi.Hint(NativeUi.Tr("Scientific gas library", "Biblioteca de gases cient\u00EDficos"));
        }
        DrawComposition();
        DrawReactivity();
        DrawPart();
        DrawSubstance();
        DrawSource();

        GUILayout.Space(8f);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private static void DrawLiveState()
    {
        if (Snapshot == null)
        {
            NativeUi.Hint(NativeUi.Tr("Reading the simulation...", "Leyendo la simulaci\u00F3n..."));
            return;
        }

        NativeUi.Section(NativeUi.Tr("LIVE STATE", "ESTADO EN VIVO"));
        NativeUi.Row(NativeUi.Tr("Phase", "Fase"), Snapshot.Phase, PhaseColor(Snapshot.Phase));
        NativeUi.Row(NativeUi.Tr("Temperature", "Temperatura"), NativeUi.Unit(Snapshot.TemperatureK, "K", 2));
        NativeUi.Row(NativeUi.Tr("Pressure (simulation)", "Presi\u00F3n (simulaci\u00F3n)"), NativeUi.Format(Snapshot.PressureSim, 2));
        NativeUi.Row(NativeUi.Tr("Pressure (estimate)", "Presi\u00F3n (estimada)"),
            Snapshot.PressurePaEstimate > 0 ? NativeUi.Unit(Snapshot.PressurePaEstimate / 1000.0, "kPa", 3) : "-");
        NativeUi.Row(NativeUi.Tr("Density (calculated)", "Densidad (calculada)"),
            Snapshot.DensityKgM3 > 0 ? NativeUi.Unit(Snapshot.DensityKgM3, "kg/m\u00B3", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Compressibility Z", "Compresibilidad Z"), NativeUi.Format(Snapshot.Compressibility, 4));
        NativeUi.Row(NativeUi.Tr("Cp at this T", "Cp a esta T"), NativeUi.Unit(Snapshot.CpJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row(NativeUi.Tr("Cv at this T", "Cv a esta T"), NativeUi.Unit(Snapshot.CvJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row(NativeUi.Tr("Viscosity", "Viscosidad"),
            Snapshot.ViscosityPaS > 0 ? NativeUi.Unit(Snapshot.ViscosityPaS * 1e6, "\u00B5Pa\u00B7s", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Thermal conductivity", "Conductividad t\u00E9rmica"),
            Snapshot.ConductivityWmK > 0 ? NativeUi.Unit(Snapshot.ConductivityWmK, "W/(m\u00B7K)", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Speed of sound", "Velocidad del sonido"),
            Snapshot.SpeedOfSoundMs > 0 ? NativeUi.Unit(Snapshot.SpeedOfSoundMs, "m/s", 1) : "-");
        NativeUi.Row(NativeUi.Tr("Mach (game)", "Mach (juego)"), NativeUi.Format(Snapshot.Mach, 3));
        NativeUi.Row(NativeUi.Tr("Moles in cell", "Moles en la celda"), NativeUi.Format(Snapshot.Moles, 4));
        NativeUi.Row(NativeUi.Tr("Flow speed (cells/s)", "Velocidad de flujo (celdas/s)"), NativeUi.Format(Snapshot.VelocityCells, 2));
        if (Snapshot.TransportEstimated)
        {
            NativeUi.Hint(NativeUi.Tr(
                "Some transport values are unavailable for this gas and are shown as '-'.",
                "Algunos valores de transporte no est\u00E1n disponibles para este gas y se muestran como '-'."));
        }
        if (Snapshot.HasUnknownNative)
        {
            NativeUi.Hint(NativeUi.Tr(
                "This mixture also contains native Combustor gases with no scientific record. Mixture values above cover the scientific fraction only.",
                "Esta mezcla tambi\u00E9n contiene gases nativos de Combustor sin ficha cient\u00EDfica. Los valores de mezcla anteriores cubren solo la fracci\u00F3n cient\u00EDfica."));
        }
        if (!string.IsNullOrEmpty(Snapshot.Note))
        {
            NativeUi.Hint(Snapshot.Note);
        }
    }

    private static void DrawComposition()
    {
        NativeUi.Section(NativeUi.Tr("COMPOSITION", "COMPOSICI\u00D3N"));
        if (Snapshot == null || Snapshot.Composition.Count == 0)
        {
            NativeUi.Hint(NativeUi.Tr("No gas in this cell.", "No hay gas en esta celda."));
            return;
        }

        if (Snapshot.Composition.Count > 1)
        {
            NativeUi.Row(NativeUi.Tr("Mixture", "Mezcla"),
                Snapshot.Composition.Count + " " + NativeUi.Tr("components", "componentes"));
        }

        for (int i = 0; i < Snapshot.Composition.Count; i++)
        {
            GasFraction f = Snapshot.Composition[i];
            GUILayout.BeginHorizontal();
            Rect chip = GUILayoutUtility.GetRect(12f, 12f, GUILayout.Width(12f), GUILayout.Height(12f));
            NativeUi.DrawSolid(chip, f.Color);
            string label = f.Label;
            if (!string.IsNullOrEmpty(f.Formula))
            {
                label += "  " + NativeUi.SubscriptFormula(f.Formula);
            }
            if (GUILayout.Button(label, NativeUi.ButtonLeft, GUILayout.Height(20f)))
            {
                if (f.Substance != null)
                {
                    Selected = f.Substance;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label(NativeUi.Percent(f.Fraction), NativeUi.LabelRight, GUILayout.Width(64f));
            GUILayout.EndHorizontal();
        }

        if (!Snapshot.HasScience)
        {
            NativeUi.Hint(NativeUi.Tr(
                "This is a native Combustor gas. It has no scientific record in the bundled NIST database.",
                "Este es un gas nativo de Combustor. No tiene ficha cient\u00EDfica en la base NIST incluida."));
        }
    }

    private static void DrawReactivity()
    {
        if (Snapshot == null || Snapshot.Composition == null || Snapshot.Composition.Count == 0)
        {
            return;
        }

        List<ReactionDefinition> reactions = ReactionCatalog.ForMixture(Snapshot.Composition);
        NativeUi.Section(NativeUi.Tr("REAL-GAS REACTIVITY", "REACTIVIDAD DE GASES REALES"));
        if (reactions.Count == 0)
        {
            NativeUi.Hint(NativeUi.Tr(
                "No real-gas reaction has both reactants in this cell.",
                "Ninguna reacción de gases reales tiene ambos reactivos en esta celda."));
            return;
        }

        int shown = Math.Min(4, reactions.Count);
        for (int i = 0; i < shown; i++)
        {
            ReactionDefinition reaction = reactions[i];
            bool hot = Snapshot.TemperatureK >= reaction.IgnitionK &&
                       (reaction.MaxTemperatureK <= 0f || Snapshot.TemperatureK <= reaction.MaxTemperatureK);
            bool pressureOk = Snapshot.PressureSim >= reaction.MinPressure &&
                              (float.IsInfinity(reaction.MaxPressure) || Snapshot.PressureSim <= reaction.MaxPressure);
            bool ready = hot && pressureOk;

            GUILayout.BeginHorizontal();
            Color old = GUI.contentColor;
            GUI.contentColor = ready ? NativeUi.Good : NativeUi.Muted;
            GUILayout.Label(reaction.DisplayTitle, NativeUi.Label, GUILayout.Width(190f));
            GUI.contentColor = old;
            GUILayout.Label(reaction.Equation, NativeUi.Small, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
            NativeUi.Hint(reaction.ConditionsText);
        }
        if (reactions.Count > shown)
        {
            NativeUi.Hint(string.Format(NativeUi.Tr(
                "+{0} more reactions involve these species.", "+{0} reacciones más implican estas especies."),
                reactions.Count - shown));
        }
        NativeUi.Hint(NativeUi.Tr(
            "Open the game's Reactions view to see every step and its conditions.",
            "Abre la vista de Reacciones del juego para ver todos los pasos y sus condiciones."));
    }

    private static void DrawPart()
    {
        if (Target == null || !Target.IsPart)
        {
            return;
        }

        switch (Target.Kind)
        {
            case GasTargetKind.Injector:
                DrawInjector(Target.Injector);
                break;
            case GasTargetKind.Valve:
                DrawValve(Target.Valve);
                break;
            case GasTargetKind.Filter:
                DrawFilter(Target.Filter);
                break;
            case GasTargetKind.Gate:
                DrawGate(Target.Gate);
                break;
            case GasTargetKind.Turbine:
                DrawTurbine(Target.Turbine);
                break;
            case GasTargetKind.Piston:
                DrawPiston(Target.Piston);
                break;
            case GasTargetKind.Igniter:
                DrawIgniter(Target.Igniter);
                break;
        }
    }

    private static void DrawInjector(Generator g)
    {
        if (g == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("INJECTOR", "INYECTOR"));
        NativeUi.Row(NativeUi.Tr("Gas index", "\u00CDndice de gas"), g.species.ToString());
        NativeUi.Row(NativeUi.Tr("Rate", "Caudal"), NativeUi.Unit(g.rate, "mol/s", 2));
        NativeUi.Row(NativeUi.Tr("Feed temperature", "Temperatura de entrada"), NativeUi.Unit(g.temperature, "K", 1));
        NativeUi.Row(NativeUi.Tr("Pressure limit", "L\u00EDmite de presi\u00F3n"), g.maxPressure > 0 ? NativeUi.Format(g.maxPressure, 2) : NativeUi.Tr("none", "ninguno"));
        NativeUi.Row(NativeUi.Tr("Enabled", "Activo"), g.enabled ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            g.enabled ? NativeUi.Good : NativeUi.Muted);
    }

    private static void DrawValve(Valve v)
    {
        if (v == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("VALVE", "V\u00C1LVULA"));
        NativeUi.Row(NativeUi.Tr("State", "Estado"), v.open ? NativeUi.Tr("Open", "Abierta") : NativeUi.Tr("Shut", "Cerrada"),
            v.open ? NativeUi.Good : NativeUi.Muted);
        NativeUi.Row(NativeUi.Tr("Mode", "Modo"), v.mode.ToString());
        NativeUi.Row(NativeUi.Tr("Sensor", "Sensor"), v.sensor.ToString());
        if (v.mode != ValveMode.Manual)
        {
            NativeUi.Row(NativeUi.Tr("Threshold", "Umbral"), NativeUi.Format(v.threshold, 2));
            NativeUi.Row(NativeUi.Tr("Band", "Banda"), NativeUi.Format(v.band, 2));
            NativeUi.Row(NativeUi.Tr("Open above", "Abre por encima"), v.openAbove ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"));
        }
        NativeUi.Row(NativeUi.Tr("Hotkey", "Tecla"), v.hotkey > 0 ? v.hotkey.ToString() : "-");
        NativeUi.Row(NativeUi.Tr("Broken", "Rota"), v.broken ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            v.broken ? NativeUi.Bad : NativeUi.Good);

        GasSimulation sim = RealGasSystemMod.Sim;
        if (sim == null)
        {
            return;
        }
        int ax = v.x;
        int ay = v.y;
        int bx = v.x;
        int by = v.y;
        if (v.vertical)
        {
            ax -= 1;
            bx += 1;
        }
        else
        {
            ay -= 1;
            by += 1;
        }
        GasSnapshot a = GasStateReader.ReadCell(sim, ax, ay);
        GasSnapshot b = GasStateReader.ReadCell(sim, bx, by);

        NativeUi.Section(NativeUi.Tr("BOTH SIDES", "AMBOS LADOS"));
        NativeUi.Row(NativeUi.Tr("Side A pressure", "Presi\u00F3n lado A"), NativeUi.Format(a.PressureSim, 2));
        NativeUi.Row(NativeUi.Tr("Side A temperature", "Temperatura lado A"), NativeUi.Unit(a.TemperatureK, "K", 1));
        NativeUi.Row(NativeUi.Tr("Side B pressure", "Presi\u00F3n lado B"), NativeUi.Format(b.PressureSim, 2));
        NativeUi.Row(NativeUi.Tr("Side B temperature", "Temperatura lado B"), NativeUi.Unit(b.TemperatureK, "K", 1));
        NativeUi.Row(NativeUi.Tr("Difference", "Diferencia"), NativeUi.Format(Math.Abs(a.PressureSim - b.PressureSim), 2));
    }

    private static void DrawFilter(Filter f)
    {
        if (f == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("FILTER", "FILTRO"));
        NativeUi.Row(NativeUi.Tr("Pass range", "Rango de paso"),
            NativeUi.Format(f.minSize, 3) + " - " + NativeUi.Format(f.maxSize, 3));
        NativeUi.Row(NativeUi.Tr("Permeability", "Permeabilidad"), NativeUi.Percent(f.permeability));
        NativeUi.Row(NativeUi.Tr("Broken", "Roto"), f.broken ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            f.broken ? NativeUi.Bad : NativeUi.Good);

        GasSimulation sim = RealGasSystemMod.Sim;
        GasGrid grid = sim != null ? sim.Grid : null;
        if (grid == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("SCIENTIFIC GASES IN RANGE", "GASES CIENT\u00CDFICOS EN RANGO"));
        int shown = 0;
        for (int i = 0; i < GasDatabase.All.Count && shown < 8; i++)
        {
            SubstanceDefinition s = GasDatabase.All[i];
            int index = GasComponentIntegration.FindSpeciesIndex(sim, s.Name);
            if (index < 0)
            {
                continue;
            }
            double size;
            try
            {
                size = grid.SpeciesSize(index);
            }
            catch
            {
                continue;
            }
            if (size >= f.minSize && size <= f.maxSize)
            {
                NativeUi.Row(s.Name, NativeUi.Format(size, 3));
                shown++;
            }
        }
        if (shown == 0)
        {
            NativeUi.Hint(NativeUi.Tr("No scientific gas in this size range.", "Ning\u00FAn gas cient\u00EDfico en este rango."));
        }
    }

    private static void DrawGate(OneWayGate g)
    {
        if (g == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("ONE-WAY GATE", "COMPUERTA UNIDIRECCIONAL"));
        NativeUi.Row(NativeUi.Tr("Direction", "Direcci\u00F3n"),
            g.forward ? NativeUi.Tr("Forward", "Adelante") : NativeUi.Tr("Back", "Atr\u00E1s"));
        NativeUi.Row(NativeUi.Tr("Flow limit", "L\u00EDmite de caudal"), g.limit > 0 ? NativeUi.Unit(g.limit, "mol/s", 2) : NativeUi.Tr("none", "ninguno"));
        NativeUi.Row(NativeUi.Tr("Last flow", "Ultimo caudal"), NativeUi.Unit(g.lastFlow, "mol/s", 3));
        NativeUi.Row(NativeUi.Tr("Broken", "Rota"), g.broken ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            g.broken ? NativeUi.Bad : NativeUi.Good);
    }

    private static void DrawTurbine(Turbine t)
    {
        if (t == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("TURBINE", "TURBINA"));
        NativeUi.Row(NativeUi.Tr("State", "Estado"), t.on ? NativeUi.Tr("On", "Activa") : NativeUi.Tr("Off", "Parada"),
            t.on ? NativeUi.Good : NativeUi.Muted);
        NativeUi.Row(NativeUi.Tr("Direction", "Direcci\u00F3n"), t.forward ? NativeUi.Tr("Forward", "Adelante") : NativeUi.Tr("Back", "Atr\u00E1s"));
        NativeUi.Row(NativeUi.Tr("Power", "Potencia"), NativeUi.Format(t.power, 2));
        NativeUi.Row(NativeUi.Tr("Max speed", "Velocidad m\u00E1xima"), NativeUi.Format(t.maxSpeed, 2));
    }

    private static void DrawPiston(Piston p)
    {
        if (p == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("PISTON", "PIST\u00D3N"));
        NativeUi.Row(NativeUi.Tr("Mass per cell", "Masa por celda"), NativeUi.Unit(p.massPerCell, "kg/u", 3));
        NativeUi.Row(NativeUi.Tr("Damping", "Amortiguaci\u00F3n"), NativeUi.Format(p.damping, 2));
        NativeUi.Row(NativeUi.Tr("Travel back / forward", "Recorrido atr\u00E1s / adelante"),
            NativeUi.Format(p.travelBack, 2) + " / " + NativeUi.Format(p.travelForward, 2));
        NativeUi.Row(NativeUi.Tr("Position", "Posici\u00F3n"), NativeUi.Format(p.pos, 3));
        NativeUi.Row(NativeUi.Tr("Velocity", "Velocidad"), NativeUi.Format(p.vel, 3));
        NativeUi.Row(NativeUi.Tr("Broken", "Roto"), p.broken ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            p.broken ? NativeUi.Bad : NativeUi.Good);
    }

    private static void DrawIgniter(Igniter igniter)
    {
        if (igniter == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("IGNITER", "ENCENDEDOR"));
        NativeUi.Row(NativeUi.Tr("Radius", "Radio"), NativeUi.Format(igniter.radius, 2));
        NativeUi.Row(NativeUi.Tr("Temperature", "Temperatura"), NativeUi.Unit(igniter.temperature, "K", 1));
        NativeUi.Row(NativeUi.Tr("Enabled", "Activo"), igniter.enabled ? NativeUi.Tr("Yes", "S\u00ED") : NativeUi.Tr("No", "No"),
            igniter.enabled ? NativeUi.Good : NativeUi.Muted);
    }

    private static void DrawSubstance()
    {
        NativeUi.Section(NativeUi.Tr("SUBSTANCE", "SUSTANCIA"));
        SubstanceDefinition s = Selected;
        if (s == null)
        {
            NativeUi.Hint(NativeUi.Tr(
                "No scientific record is available for this gas. Only the game's native values are shown.",
                "No hay ficha cient\u00EDfica para este gas. Solo se muestran los valores nativos del juego."));
            return;
        }

        GUILayout.BeginHorizontal();
        Color old = GUI.contentColor;
        GUI.contentColor = s.Color;
        GUILayout.Label(s.Name + "  " + s.FormulaDisplay, NativeUi.LabelBold);
        GUI.contentColor = old;
        GUILayout.FlexibleSpace();
        GUILayout.Label(s.CategoryDisplay, NativeUi.SmallRight, GUILayout.Width(90f));
        GUILayout.EndHorizontal();

        NativeUi.Row(NativeUi.Tr("Chemical formula", "F\u00F3rmula qu\u00EDmica"), s.FormulaDisplay);
        NativeUi.Row("CAS", s.Cas);
        NativeUi.Row(NativeUi.Tr("Molar mass", "Masa molar"), NativeUi.Unit(s.MolarMass, "g/mol", 4));
        NativeUi.Row(NativeUi.Tr("Reference state", "Estado de referencia"), s.ReferencePhase ?? "-");
        NativeUi.Row(NativeUi.Tr("Reference conditions", "Condiciones de referencia"),
            NativeUi.Format(s.ReferenceTemperatureK, 2) + " K, " + NativeUi.Format(s.ReferencePressurePa / 1000.0, 3) + " kPa");
        NativeUi.Row(NativeUi.Tr("Density at reference", "Densidad de referencia"), NativeUi.Unit(s.ReferenceDensityKgM3, "kg/m\u00B3", 4));
        NativeUi.Row(NativeUi.Tr("Cp at 298.15 K", "Cp a 298.15 K"), NativeUi.Unit(s.ReferenceCpJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row(NativeUi.Tr("Cv at 298.15 K", "Cv a 298.15 K"), NativeUi.Unit(s.ReferenceCvJMolK, "J/(mol\u00B7K)", 2));
        NativeUi.Row(NativeUi.Tr("Viscosity at 298.15 K", "Viscosidad a 298.15 K"),
            s.ReferenceViscosityPaS > 0 ? NativeUi.Unit(s.ReferenceViscosityPaS * 1e6, "\u00B5Pa\u00B7s", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Conductivity at 298.15 K", "Conductividad a 298.15 K"),
            s.ReferenceConductivityWmK > 0 ? NativeUi.Unit(s.ReferenceConductivityWmK, "W/(m\u00B7K)", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Critical temperature", "Temperatura cr\u00EDtica"),
            s.HasCritical ? NativeUi.Unit(s.CriticalTemperatureK, "K", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Critical pressure", "Presi\u00F3n cr\u00EDtica"),
            s.HasCritical ? NativeUi.Unit(s.CriticalPressureMPa, "MPa", 4) : "-");
        NativeUi.Row(NativeUi.Tr("Critical density", "Densidad cr\u00EDtica"),
            SubstanceDefinition.Finite(s.CriticalDensityKgM3) ? NativeUi.Unit(s.CriticalDensityKgM3, "kg/m\u00B3", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Acentric factor", "Factor ac\u00E9ntrico"),
            SubstanceDefinition.Finite(s.AcentricFactor) ? NativeUi.Format(s.AcentricFactor, 4) : "-");
        NativeUi.Row(NativeUi.Tr("Normal boiling point", "Punto de ebullici\u00F3n normal"),
            SubstanceDefinition.Finite(s.NormalBoilingK) ? NativeUi.Unit(s.NormalBoilingK, "K", 2) : "-");
        NativeUi.Row(NativeUi.Tr("Dipole moment", "Momento dipolar"),
            SubstanceDefinition.Finite(s.DipoleDebye) ? NativeUi.Unit(s.DipoleDebye, "D", 3) : "-");

        NativeUi.Section(NativeUi.Tr("SAFETY", "SEGURIDAD"));
        NativeUi.Row(NativeUi.Tr("Classification", "Clasificaci\u00F3n"), s.HazardClass, s.Oxidizer ? NativeUi.Warn : NativeUi.Ink);
        NativeUi.Row("GHS", s.Ghs);
        NativeUi.Row("NFPA 704", s.Nfpa);
        NativeUi.Hint(NativeUi.Tr(
            "Reacts in the sandbox through the game's native reaction engine. Missions keep Combustor's built-in chemistry.",
            "Reacciona en el sandbox mediante el motor de reacciones nativo del juego. Las misiones mantienen la qu\u00EDmica interna de Combustor."));

        NativeUi.Section(NativeUi.Tr("DESCRIPTION", "DESCRIPCI\u00D3N"));
        NativeUi.Hint(s.Description);
    }

    private static void DrawSource()
    {
        if (Selected == null)
        {
            return;
        }
        NativeUi.Section(NativeUi.Tr("DATA SOURCE", "FUENTE DE DATOS"));
        NativeUi.Hint(Selected.SourceSummary);
        if (!string.IsNullOrEmpty(Selected.Notes))
        {
            NativeUi.Hint(Selected.Notes);
        }
        NativeUi.Hint(NativeUi.Tr(
            "Reference values are not universal constants. Viscosity, thermal conductivity, density and Cp are evaluated at the live temperature; density and Z use Peng-Robinson.",
            "Los valores de referencia no son constantes universales. La viscosidad, la conductividad t\u00E9rmica, la densidad y el Cp se eval\u00FAan a la temperatura real; la densidad y Z usan Peng-Robinson."));
    }

    private static bool Contains(SubstanceDefinition substance)
    {
        if (Snapshot == null)
        {
            return false;
        }
        for (int i = 0; i < Snapshot.Composition.Count; i++)
        {
            if (Snapshot.Composition[i].Substance == substance)
            {
                return true;
            }
        }
        return false;
    }

    private static Color PhaseColor(string phase)
    {
        if (string.IsNullOrEmpty(phase))
        {
            return NativeUi.Muted;
        }
        if (phase.IndexOf("liquid", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return NativeUi.Warn;
        }
        if (phase.IndexOf("supercritical", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return NativeUi.Warn;
        }
        if (phase.IndexOf("vacuum", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return NativeUi.Muted;
        }
        return NativeUi.Good;
    }
}
