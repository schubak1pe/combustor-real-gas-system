using System;
using System.Text;
using Il2CppGasSim;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// Thin adapter over Combustor's own IMGUI skin. Every colour, font and button
/// texture comes from <see cref="SimSkin"/>, so the mod inherits the game's look.
/// </summary>
internal static class NativeUi
{
    internal static GUIStyle Panel;
    internal static GUIStyle Label;
    internal static GUIStyle Title;
    internal static GUIStyle Dim;
    internal static GUIStyle Button;
    internal static GUIStyle Card;
    internal static GUIStyle TextField;
    internal static GUIStyle ListItem;

    internal static GUIStyle LabelBold;
    internal static GUIStyle LabelRight;
    internal static GUIStyle LabelWrap;
    internal static GUIStyle DimWrap;
    internal static GUIStyle Small;
    internal static GUIStyle SmallRight;
    internal static GUIStyle ButtonLeft;
    internal static GUIStyle Chip;
    internal static GUIStyle Center;
    internal static GUIStyle TitleSmall;

    internal static Color Accent = new Color(0.98f, 0.72f, 0.18f, 1f);
    internal static Color Ink = new Color(0.88f, 0.9f, 0.95f, 1f);
    internal static Color Muted = new Color(0.55f, 0.6f, 0.68f, 1f);
    internal static Color Good = new Color(0.55f, 0.92f, 0.6f, 1f);
    internal static Color Warn = new Color(1f, 0.72f, 0.3f, 1f);
    internal static Color Bad = new Color(1f, 0.45f, 0.42f, 1f);
    internal static Color PanelBg = new Color(0.045f, 0.055f, 0.07f, 0.985f);
    internal static Color HeaderBg = new Color(0.03f, 0.04f, 0.052f, 1f);
    internal static Color CardBg = new Color(0.075f, 0.09f, 0.11f, 0.96f);
    internal static Color RuleColor = new Color(1f, 1f, 1f, 0.10f);

    internal static GasSimHud CurrentHud;
    private static bool stylesReady;
    private static Texture2D white;
    private static bool subscriptSupport;
    private static bool subscriptChecked;
    private static string language = "en";
    private static float languageAt;
    internal static Rect ActivePanelRect;
    internal static bool PanelVisible;

    private static string toastText;
    private static float toastUntil;

    internal static void Ensure(GasSimHud hud)
    {
        if (hud == null)
        {
            return;
        }
        if (stylesReady && CurrentHud == hud)
        {
            return;
        }

        CurrentHud = hud;
        try
        {
            SimSkin.Ensure();
        }
        catch
        {
        }

        Panel = Copy(SimSkin.Panel, GUI.skin.box);
        Label = Copy(SimSkin.Label, GUI.skin.label);
        Title = Copy(SimSkin.Title, GUI.skin.label);
        Dim = Copy(SimSkin.Dim, GUI.skin.label);
        Button = Copy(SimSkin.Button, GUI.skin.button);
        Card = Copy(SimSkin.Card, GUI.skin.box);
        TextField = Copy(SimSkin.TextField, GUI.skin.textField);
        ListItem = Copy(SimSkin.ListItem, GUI.skin.button);

        Accent = SafeColor(SimSkin.Accent, Accent);
        Ink = SafeColor(SimSkin.Ink, Ink);

        LabelBold = Copy(Label, GUI.skin.label);
        LabelBold.fontStyle = FontStyle.Bold;

        LabelRight = Copy(Label, GUI.skin.label);
        LabelRight.alignment = TextAnchor.MiddleRight;

        LabelWrap = Copy(Label, GUI.skin.label);
        LabelWrap.wordWrap = true;
        LabelWrap.clipping = TextClipping.Clip;

        DimWrap = Copy(Dim, GUI.skin.label);
        DimWrap.wordWrap = true;
        DimWrap.clipping = TextClipping.Clip;

        Small = Copy(Dim, GUI.skin.label);
        Small.fontSize = Mathf.Max(9, Small.fontSize - 1);

        SmallRight = Copy(Small, GUI.skin.label);
        SmallRight.alignment = TextAnchor.MiddleRight;

        Center = Copy(Dim, GUI.skin.label);
        Center.alignment = TextAnchor.MiddleCenter;

        ButtonLeft = Copy(Button, GUI.skin.button);
        ButtonLeft.alignment = TextAnchor.MiddleLeft;
        ButtonLeft.padding = new RectOffset(10, 6, 2, 2);

        Chip = Copy(Dim, GUI.skin.label);
        Chip.alignment = TextAnchor.MiddleCenter;
        Chip.fontStyle = FontStyle.Bold;

        TitleSmall = Copy(Title, GUI.skin.label);
        TitleSmall.fontSize = Mathf.Max(11, TitleSmall.fontSize - 1);

        try
        {
            white = SimSkin.White;
        }
        catch
        {
            white = null;
        }
        if (white == null)
        {
            white = MakeWhite();
        }

        if (!subscriptChecked)
        {
            subscriptChecked = true;
            try
            {
                Font font = SimSkin.TextFont;
                subscriptSupport = font != null && font.HasCharacter('\u2082') && font.HasCharacter('\u2083');
            }
            catch
            {
                subscriptSupport = false;
            }
        }

        stylesReady = true;
    }

    internal static void Invalidate()
    {
        stylesReady = false;
        CurrentHud = null;
        PanelVisible = false;
        ActivePanelRect = default(Rect);
    }

    internal static void Dispose()
    {
        Invalidate();
        try
        {
            if (white != null)
            {
                UnityEngine.Object.Destroy(white);
            }
        }
        catch
        {
        }
        white = null;
        Panel = null;
        Label = null;
        Title = null;
        Dim = null;
        Button = null;
        Card = null;
        TextField = null;
        ListItem = null;
        LabelBold = null;
        LabelRight = null;
        LabelWrap = null;
        DimWrap = null;
        Small = null;
        SmallRight = null;
        ButtonLeft = null;
        Chip = null;
        Center = null;
        TitleSmall = null;
    }

    internal static string Tr(string english, string spanish)
    {
        return Spanish() ? spanish : english;
    }

    internal static bool Spanish()
    {
        if (Time.realtimeSinceStartup >= languageAt)
        {
            languageAt = Time.realtimeSinceStartup + 1f;
            try
            {
                language = L.Language ?? "en";
            }
            catch
            {
                language = "en";
            }
        }
        return language.StartsWith("es", StringComparison.OrdinalIgnoreCase);
    }

    internal static string SubscriptFormula(string formula)
    {
        if (string.IsNullOrEmpty(formula))
        {
            return string.Empty;
        }
        if (!subscriptSupport)
        {
            return formula;
        }
        StringBuilder sb = new StringBuilder(formula.Length + 4);
        char previous = '\0';
        for (int i = 0; i < formula.Length; i++)
        {
            char c = formula[i];
            if (c >= '0' && c <= '9' && (char.IsLetter(previous) || previous == ')' || previous == ']'))
            {
                sb.Append((char)('\u2080' + (c - '0')));
            }
            else
            {
                sb.Append(c);
            }
            previous = c;
        }
        return sb.ToString();
    }

    internal static string Format(double value, int decimals = 3)
    {
        return GasDatabase.FormatNumber(value, decimals);
    }

    internal static string Unit(double value, string unit, int decimals = 3)
    {
        if (!SubstanceDefinition.Finite(value))
        {
            return "-";
        }
        return Format(value, decimals) + " " + unit;
    }

    internal static string Percent(double fraction)
    {
        if (!SubstanceDefinition.Finite(fraction))
        {
            return "-";
        }
        return Format(fraction * 100.0, 2) + "%";
    }

    internal static string ColorTag(Color color, string text)
    {
        string hex = "#" + ColorUtility.ToHtmlStringRGB(color);
        return "<color=" + hex + ">" + text + "</color>";
    }

    internal static void Toast(string text, float seconds = 3f)
    {
        toastText = text;
        toastUntil = Time.realtimeSinceStartup + seconds;
    }

    internal static void DrawToast()
    {
        if (string.IsNullOrEmpty(toastText) || Time.realtimeSinceStartup > toastUntil)
        {
            return;
        }
        Ensure(CurrentHud);
        float width = Mathf.Min(520f, Screen.width - 40f);
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height - 54f, width, 28f);
        DrawSolid(rect, new Color(0.03f, 0.04f, 0.05f, 0.96f));
        DrawBorder(rect, new Color(Accent.r, Accent.g, Accent.b, 0.55f));
        GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 20f), toastText, Center);
    }

    internal static void DrawBackdrop()
    {
        DrawSolid(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.58f));
    }

    internal static void DrawWindow(Rect rect, string title, string subtitle, out bool close)
    {
        ActivePanelRect = rect;
        PanelVisible = true;

        DrawSolid(rect, new Color(0.02f, 0.028f, 0.038f, 0.99f));
        if (Panel != null)
        {
            GUI.Box(rect, GUIContent.none, Panel);
        }
        DrawBorder(rect, new Color(Accent.r, Accent.g, Accent.b, 0.32f));
        DrawSolid(new Rect(rect.x, rect.y, rect.width, 38f), HeaderBg);
        DrawSolid(new Rect(rect.x, rect.y + 37f, rect.width, 1f), new Color(Accent.r, Accent.g, Accent.b, 0.45f));
        DrawSolid(new Rect(rect.x, rect.y, 3f, rect.height), new Color(Accent.r, Accent.g, Accent.b, 0.85f));

        GUI.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 78f, 19f), title, TitleSmall);
        if (!string.IsNullOrEmpty(subtitle))
        {
            GUI.Label(
                new Rect(rect.x + 12f, rect.y + 22f, rect.width - 78f, 12f),
                subtitle,
                Small);
        }

        close = GUI.Button(new Rect(rect.x + rect.width - 30f, rect.y + 6f, 22f, 21f), "X", Button);
        GUI.Label(
            new Rect(rect.x + 12f, rect.y + rect.height - 20f, rect.width - 24f, 16f),
            Tr("Esc closes  \u00B7  right-click a component for the menu", "Esc cierra  \u00B7  clic derecho en un componente para el men\u00FA"),
            Small);
        DrawSolid(new Rect(rect.x + 8f, rect.y + rect.height - 23f, rect.width - 16f, 1f), RuleColor);
    }

    internal static Rect ContentRect(Rect window)
    {
        return new Rect(window.x + 12f, window.y + 46f, window.width - 24f, window.height - 72f);
    }

    internal static void Section(string title)
    {
        GUILayout.Space(6f);
        Color old = GUI.contentColor;
        GUI.contentColor = Accent;
        GUILayout.Label(title.ToUpperInvariant(), LabelBold);
        GUI.contentColor = old;
        GUILayout.Space(1f);
    }

    internal static void Row(string label, string value)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, Label);
        GUILayout.FlexibleSpace();
        GUILayout.Label(value ?? "-", LabelRight);
        GUILayout.EndHorizontal();
    }

    internal static void Row(string label, string value, Color valueColor)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, Label);
        GUILayout.FlexibleSpace();
        Color old = GUI.contentColor;
        GUI.contentColor = valueColor;
        GUILayout.Label(value ?? "-", LabelRight);
        GUI.contentColor = old;
        GUILayout.EndHorizontal();
    }

    internal static void Hint(string text)
    {
        GUILayout.Label(text, DimWrap);
    }

    internal static void Divider()
    {
        GUILayout.Space(4f);
        Rect r = GUILayoutUtility.GetRect(1f, 1f);
        DrawSolid(new Rect(r.x, r.y, Mathf.Max(1f, r.width), 1f), RuleColor);
        GUILayout.Space(3f);
    }

    internal static void CardBox(Action body)
    {
        GUILayout.BeginVertical(Card);
        body?.Invoke();
        GUILayout.EndVertical();
    }

    internal static void DrawSolid(Rect rect, Color color)
    {
        Texture2D texture = white;
        if (texture == null)
        {
            texture = MakeWhite();
        }
        if (texture == null)
        {
            return;
        }
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, texture);
        GUI.color = old;
    }

    internal static void DrawBorder(Rect rect, Color color)
    {
        DrawSolid(new Rect(rect.x, rect.y, rect.width, 1f), color);
        DrawSolid(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
        DrawSolid(new Rect(rect.x, rect.y, 1f, rect.height), color);
        DrawSolid(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
    }

    internal static void DrawChip(Rect rect, Color color, string text, bool selected)
    {
        DrawSolid(rect, selected ? new Color(Accent.r, Accent.g, Accent.b, 0.22f) : new Color(1f, 1f, 1f, 0.035f));
        DrawSolid(new Rect(rect.x, rect.y, 3f, rect.height), color);
        Color old = GUI.contentColor;
        GUI.contentColor = selected ? Ink : Muted;
        GUI.Label(new Rect(rect.x + 7f, rect.y, rect.width - 9f, rect.height), text, Label);
        GUI.contentColor = old;
    }

    internal static bool IsOver(Vector2 guiPoint)
    {
        return PanelVisible && ActivePanelRect.Contains(guiPoint);
    }

    private static GUIStyle Copy(GUIStyle source, GUIStyle fallback)
    {
        GUIStyle style;
        try
        {
            style = new GUIStyle(source ?? fallback);
        }
        catch
        {
            style = new GUIStyle(fallback);
        }
        try
        {
            style.richText = true;
        }
        catch
        {
        }
        return style;
    }

    private static Color SafeColor(Color value, Color fallback)
    {
        if (value.a <= 0.001f && value.r <= 0.001f && value.g <= 0.001f && value.b <= 0.001f)
        {
            return fallback;
        }
        return value;
    }

    private static Texture2D MakeWhite()
    {
        try
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return texture;
        }
        catch
        {
            return null;
        }
    }
}
