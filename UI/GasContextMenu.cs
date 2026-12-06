using System;
using Il2CppGasSim;
using MelonLoader;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Small native-styled menu shown by right-clicking a gas component. The menu
/// replaces the native right-click removal only on compatible components and
/// keeps a Remove row, so the original behaviour is still one click away.
/// </summary>
internal static class GasContextMenu
{
    internal static bool Open;
    internal static GasTarget Target;
    internal static Rect PanelRect;
    private static Vector2 position = new Vector2(-1f, -1f);
    private static bool positionSet;

    internal static void Show(GasTarget target)
    {
        Target = target;
        Open = target != null;
        position = new Vector2(-1f, -1f);
        positionSet = false;
    }

    internal static void ShowAt(GasTarget target, Vector2 guiPosition)
    {
        Target = target;
        Open = target != null;
        position = guiPosition;
        positionSet = true;
    }

    internal static void Close()
    {
        Open = false;
        Target = null;
        PanelRect = default(Rect);
    }

    private static Rect CloseRect =>
        new Rect(PanelRect.x + PanelRect.width - 28f, PanelRect.y + 4f, 22f, 20f);

    /// <summary>
    /// Handles the menu from GasSimInput.Update, before the game's OnGUI can
    /// consume the mouse event. This keeps the menu from trapping the player.
    /// </summary>
    internal static bool HandleInput(GasSimInput input)
    {
        if (!Open || Target == null)
        {
            return false;
        }

        bool escape = false;
        try
        {
            escape = SimInputAdapter.KeyPressed(KeyCode.Escape);
        }
        catch
        {
        }
        if (escape)
        {
            Close();
            return true;
        }

        bool left = false;
        bool right = false;
        try
        {
            left = SimInputAdapter.ButtonPressed(SimInputAdapter.Btn.Left);
            right = SimInputAdapter.ButtonPressed(SimInputAdapter.Btn.Right);
        }
        catch
        {
            return false;
        }
        if (!left && !right)
        {
            return false;
        }

        Vector2 mouse = SimInputAdapter.MousePosition;
        Vector2 gui = new Vector2(mouse.x, Screen.height - mouse.y);
        if (PanelRect.width <= 0f || PanelRect.height <= 0f)
        {
            return false;
        }
        if (!PanelRect.Contains(gui))
        {
            Close();
            return true;
        }
        if (right)
        {
            return true;
        }
        if (CloseRect.Contains(gui))
        {
            Close();
            return true;
        }

        float rowY = PanelRect.y + 28f + 4f;
        Rect row = new Rect(PanelRect.x + 4f, rowY, PanelRect.width - 8f, 25f);
        if (row.Contains(gui))
        {
            GasInformationPanel.OpenPanel(Target);
            Close();
            return true;
        }
        row.y += 27f;
        if (row.Contains(gui))
        {
            SubstanceLibraryUI.OpenLibrary(Target.Kind == GasTargetKind.Injector ? Target.Injector : null);
            Close();
            return true;
        }
        if (Target.IsPart)
        {
            row.y += 27f;
            if (row.Contains(gui))
            {
                GasComponentIntegration.RemoveTarget(input, Target);
                Close();
                return true;
            }
        }
        return true;
    }

    internal static void Draw()
    {
        if (!Open || Target == null)
        {
            return;
        }

        NativeUi.Ensure(RealGasSystemMod.Hud);
        Event ev = Event.current;
        Vector2 mouse = ev != null ? ev.mousePosition : Vector2.zero;

        if (!positionSet)
        {
            position = mouse;
            positionSet = true;
        }

        if (ev != null)
        {
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            {
                Close();
                ev.Use();
                return;
            }
            if (ev.type == EventType.MouseDown && ev.button == 1 && !PanelRect.Contains(mouse))
            {
                Close();
                ev.Use();
                return;
            }
            if (ev.type == EventType.MouseDown && ev.button == 0 && PanelRect.width > 0f && !PanelRect.Contains(mouse))
            {
                Close();
                ev.Use();
                return;
            }
        }

        int rows = Target.IsPart ? 3 : 2;
        float width = 250f;
        float header = 28f;
        float row = 27f;
        float height = header + rows * row + 8f;
        float x = Mathf.Clamp(position.x, 4f, Mathf.Max(4f, Screen.width - width - 4f));
        float y = Mathf.Clamp(position.y, 4f, Mathf.Max(4f, Screen.height - height - 4f));
        PanelRect = new Rect(x, y, width, height);

        NativeUi.DrawSolid(PanelRect, NativeUi.PanelBg);
        NativeUi.DrawBorder(PanelRect, new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.38f));
        NativeUi.DrawSolid(new Rect(PanelRect.x, PanelRect.y, PanelRect.width, header), NativeUi.HeaderBg);
        NativeUi.DrawSolid(new Rect(PanelRect.x, PanelRect.y + header - 1f, PanelRect.width, 1f),
            new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.55f));
        NativeUi.DrawSolid(new Rect(PanelRect.x, PanelRect.y, 2f, PanelRect.height), NativeUi.Accent);

        GUI.Label(new Rect(PanelRect.x + 10f, PanelRect.y + 3f, PanelRect.width - 44f, 22f),
            Target.KindLabel, NativeUi.LabelBold);
        if (GUI.Button(CloseRect, "X", NativeUi.Button))
        {
            Close();
            return;
        }

        float rowY = PanelRect.y + header + 4f;
        if (MenuRow(new Rect(PanelRect.x + 4f, rowY, PanelRect.width - 8f, row - 2f),
                NativeUi.Tr("Information", "Informaci\u00F3n"), true))
        {
            GasInformationPanel.OpenPanel(Target);
            Close();
        }
        rowY += row;

        if (MenuRow(new Rect(PanelRect.x + 4f, rowY, PanelRect.width - 8f, row - 2f),
                "+ GAS", false))
        {
            SubstanceLibraryUI.OpenLibrary(Target.Kind == GasTargetKind.Injector ? Target.Injector : null);
            Close();
        }
        rowY += row;

        if (Target.IsPart)
        {
            if (MenuRow(new Rect(PanelRect.x + 4f, rowY, PanelRect.width - 8f, row - 2f),
                    NativeUi.Tr("Remove component", "Quitar componente"), false))
            {
                GasComponentIntegration.RemoveTarget(RealGasSystemMod.Input, Target);
                Close();
            }
        }
    }

    private static bool MenuRow(Rect rect, string text, bool highlight)
    {
        bool hover = rect.Contains(Event.current != null ? Event.current.mousePosition : Vector2.zero);
        if (hover)
        {
            NativeUi.DrawSolid(rect, new Color(NativeUi.Accent.r, NativeUi.Accent.g, NativeUi.Accent.b, 0.16f));
        }
        Color old = GUI.contentColor;
        GUI.contentColor = highlight ? NativeUi.Accent : NativeUi.Ink;
        bool clicked = GUI.Button(rect, text, NativeUi.ButtonLeft);
        GUI.contentColor = old;
        return clicked;
    }
}
