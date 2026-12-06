using System;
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

        GUI.Label(new Rect(PanelRect.x + 10f, PanelRect.y + 3f, PanelRect.width - 20f, 22f),
            Target.KindLabel, NativeUi.LabelBold);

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
