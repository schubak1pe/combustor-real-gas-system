using System;
using System.Collections;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Il2CppGasSim;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;

namespace RealGasSystem;

/// <summary>
/// REAL GAS SYSTEM. Adds a scientific substance database and native-styled
/// information/library UI on top of Combustor's existing continuum gas solver.
/// </summary>
public sealed partial class RealGasSystemMod : MelonMod
{
    internal static GasSimulation Sim;
    internal static GasSimInput Input;
    internal static GasSimHud Hud;
    internal static bool Enabled;

    private static readonly HarmonyLib.Harmony Hooks = new HarmonyLib.Harmony("combustor.real-gas-system");
    private static bool guiDisabledByUs;
    private static float nextFindAt;
    private static bool errorLogged;
    private static string capturePath;
    private static RenderTexture captureRT;
    private static bool captureActive;
    private static int hudCalls;
    private static int melonGuiCalls;
    private static bool screenshotPending;
    private static bool tourRunning;

    public override void OnGUI()
    {
        melonGuiCalls++;
        if (melonGuiCalls == 1 || melonGuiCalls % 300 == 0)
        {
            MelonLogger.Msg("Real Gas System MelonGUI calls=" + melonGuiCalls
                + " event=" + (Event.current != null ? Event.current.type.ToString() : "null"));
        }
    }

    internal static void RequestScreenshot(string path)
    {
        capturePath = path;
    }

    private static void TryScreenshotHotkey()
    {
        if (screenshotPending || tourRunning)
        {
            return;
        }
        bool pressed = false;
        bool tour = false;
        try
        {
            pressed = SimInputAdapter.KeyPressed(KeyCode.F10);
            tour = SimInputAdapter.KeyPressed(KeyCode.F11);
        }
        catch
        {
        }
        if (!pressed && !tour)
        {
            return;
        }

        if (tour)
        {
            tourRunning = true;
            screenshotPending = true;
            try
            {
                MelonCoroutines.Start(ScreenshotTourRoutine());
            }
            catch (Exception ex)
            {
                tourRunning = false;
                screenshotPending = false;
                MelonLogger.Warning("Real Gas System screenshot tour: " + ex.Message);
            }
            return;
        }

        screenshotPending = true;
        try
        {
            string path = NextShotPath("real");
            MelonCoroutines.Start(CaptureRoutine(path));
            NativeUi.Toast(NativeUi.Tr("Screenshot saved: ", "Captura guardada: ") + Path.GetFileName(path), 4f);
        }
        catch (Exception ex)
        {
            screenshotPending = false;
            MelonLogger.Warning("Real Gas System screenshot hotkey: " + ex.Message);
        }
    }

    private static string NextShotPath(string prefix)
    {
        string dir = Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "UserData", "rgs_shots");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
    }

    private static IEnumerator ScreenshotTourRoutine()
    {
        GasSimulation sim = Sim;
        GasSimInput input = Input;
        if (sim == null || sim.Grid == null || sim.Grid.Generators == null || sim.Grid.Generators.Count == 0)
        {
            NativeUi.Toast(NativeUi.Tr("Place an injector first.", "Coloca un inyector primero."), 4f);
            tourRunning = false;
            screenshotPending = false;
            yield break;
        }

        Generator generator = sim.Grid.Generators[0];
        GasTarget target = null;
        bool found = generator != null && GasComponentIntegration.TryGetTarget(input, generator.x, generator.y, out target);
        if (!found || target == null)
        {
            NativeUi.Toast(NativeUi.Tr("Could not target the injector.", "No se pudo seleccionar el inyector."), 4f);
            tourRunning = false;
            screenshotPending = false;
            yield break;
        }

        Vector2 gui = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        try
        {
            if (input != null && input._renderer != null)
            {
                Vector2 cellGui;
                if (input._renderer.CellToGui(generator.x, generator.y, out cellGui))
                {
                    gui = cellGui;
                }
            }
        }
        catch
        {
        }

        GasContextMenu.ShowAt(target, gui);
        yield return null;
        yield return null;
        yield return CaptureFrame(NextShotPath("real_menu"));
        GasContextMenu.Close();

        GasInformationPanel.OpenPanel(target);
        yield return null;
        yield return null;
        yield return CaptureFrame(NextShotPath("real_info"));
        GasInformationPanel.Close();

        SubstanceLibraryUI.OpenLibrary(generator);
        yield return null;
        yield return null;
        yield return CaptureFrame(NextShotPath("real_library"));
        SubstanceLibraryUI.Close();

        NativeUi.Toast(NativeUi.Tr("Screenshot tour saved to UserData\\rgs_shots", "Capturas guardadas en UserData\\rgs_shots"), 5f);
        tourRunning = false;
        screenshotPending = false;
    }

    private static IEnumerator CaptureFrame(string path)
    {
        yield return new WaitForEndOfFrame();
        try
        {
            Texture2D texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            File.WriteAllBytes(path, png);
            UnityEngine.Object.Destroy(texture);
            MelonLogger.Msg("Real Gas System screenshot saved: " + path + " bytes=" + png.Length);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System screenshot: " + ex.Message);
        }
    }

    private static IEnumerator CaptureRoutine(string path)
    {
        yield return new WaitForEndOfFrame();
        try
        {
            Texture2D texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            File.WriteAllBytes(path, png);
            UnityEngine.Object.Destroy(texture);
            MelonLogger.Msg("Real Gas System screenshot saved: " + path + " bytes=" + png.Length);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System screenshot: " + ex.Message);
        }
        finally
        {
            screenshotPending = false;
        }
    }

    internal static bool CaptureUi(string path)
    {
        if (Hud == null)
        {
            return false;
        }
        RenderTexture rt = null;
        try
        {
            rt = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            rt.Create();
            Graphics.SetRenderTarget(rt);
            GL.Clear(true, true, new Color(0.018f, 0.027f, 0.038f, 1f));

            Event previous = Event.s_Current;
            Event ev = new Event();
            ev.type = EventType.Repaint;
            ev.mousePosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Event.s_Current = ev;
            bool previousAllow = Event.s_AllowOutsideOnGUI;
            Event.s_AllowOutsideOnGUI = true;

            MelonLogger.Msg("Real Gas System capture: Event.current=" +
                            (Event.current != null ? Event.current.type.ToString() : "null"));
            try
            {
                GUIUtility.BeginGUI(0, Hud.GetInstanceID(), 1);
                MelonLogger.Msg("Real Gas System capture: BeginGUI ok");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("Real Gas System BeginGUI failed: " + ex.Message);
                Event.s_Current = previous;
                Event.s_AllowOutsideOnGUI = previousAllow;
                return false;
            }

            try
            {
                Hud.OnGUI();
                MelonLogger.Msg("Real Gas System capture: Hud.OnGUI ok");
                GUIUtility.EndGUI(1);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("Real Gas System Hud.OnGUI failed: " + ex.Message);
                try
                {
                    GUIUtility.EndGUI(1);
                }
                catch
                {
                }
                Event.s_Current = previous;
                Event.s_AllowOutsideOnGUI = previousAllow;
                return false;
            }
            Event.s_Current = previous;
            Event.s_AllowOutsideOnGUI = previousAllow;

            RenderTexture.active = rt;
            Texture2D texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            File.WriteAllBytes(path, png);
            UnityEngine.Object.Destroy(texture);
            MelonLogger.Msg("Real Gas System capture: " + path + " bytes=" + png.Length);
            return true;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning("Real Gas System CaptureUi: " + ex);
            return false;
        }
        finally
        {
            RenderTexture.active = null;
            Graphics.SetRenderTarget(null);
            if (rt != null)
            {
                rt.Release();
                UnityEngine.Object.Destroy(rt);
            }
        }
    }

    public override void OnInitializeMelon()
    {
        try
        {
            Patch(typeof(GasSimHud), "OnGUI", nameof(HudPrefix), nameof(HudPostfix), nameof(HudFinalizer));
            Patch(typeof(GasSimHud), "DrawOverlay", nameof(OverlayPrefix), null);
            Patch(typeof(GasSimHud), "DrawInjectorPanel", null, nameof(InjectorPanelPostfix));
            Patch(typeof(GasSimHud), "BlocksPointer", null, nameof(BlocksPointerPostfix));
            Patch(typeof(GasSimHud), "OverPanel", null, nameof(OverPanelPostfix));
            Patch(typeof(GasSimInput), "Update", nameof(BeforeInput), null);
            Enabled = true;
            try
            {
                Application.runInBackground = true;
            }
            catch
            {
            }
            GasDataValidationReport report = GasDataValidator.Run();
            if (report.Ok)
            {
                LoggerInstance.Msg("Real Gas System database: " + GasDatabase.All.Count + " substances, " +
                                   report.Warnings.Count + " notes.");
            }
            else
            {
                for (int i = 0; i < report.Errors.Count; i++)
                {
                    LoggerInstance.Error("Real Gas System data: " + report.Errors[i]);
                }
            }
#if RGS_SELFTEST
            InstallTestQuitPatch();
#endif
            GasComponentIntegration.EnsureContent();
            ReactionIntegration.EnsureReactions();
            LoggerInstance.Msg("Real Gas System ready. Right-click a gas component and choose Information, or open + GAS on an injector.");
        }
        catch (Exception ex)
        {
            Enabled = false;
            Hooks.UnpatchSelf();
            LoggerInstance.Error("Real Gas System could not start:\n" + ex);
        }
    }

    public override void OnDeinitializeMelon()
    {
        Enabled = false;
        try
        {
            CloseAll();
            Hooks.UnpatchSelf();
        }
        catch
        {
        }
        NativeUi.Invalidate();
        NativeUi.Dispose();
    }

    public override void OnUpdate()
    {
        if (!Enabled)
        {
            return;
        }

        try
        {
            Application.runInBackground = true;
            RefreshReferences();
            GasComponentIntegration.EnsureContent();
            ReactionIntegration.EnsureReactions();
            if (GasInformationPanel.Open)
            {
                GasInformationPanel.Refresh(false);
            }

            TryScreenshotHotkey();
#if RGS_SELFTEST
            RunSelfTest();
#endif
        }
        catch (Exception ex)
        {
            if (!errorLogged)
            {
                errorLogged = true;
                MelonLogger.Warning("Real Gas System update: " + ex.Message);
            }
        }
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        CloseAll();
        NativeUi.Invalidate();
        Sim = null;
        Input = null;
        Hud = null;
        nextFindAt = 0f;
    }

    private static void CloseAll()
    {
        GasContextMenu.Close();
        GasInformationPanel.Close();
        SubstanceLibraryUI.Close();
        NativeUi.PanelVisible = false;
    }

    private static void RefreshReferences()
    {
        if (Sim != null && Hud != null && Input != null)
        {
            return;
        }
        float now = Time.realtimeSinceStartup;
        if (now < nextFindAt)
        {
            return;
        }
        nextFindAt = now + 1f;

        if (Hud == null)
        {
            Hud = FindOne<GasSimHud>();
        }
        if (Sim == null && Hud != null)
        {
            Sim = Hud._sim;
        }
        if (Sim == null)
        {
            Sim = FindOne<GasSimulation>();
        }
        if (Input == null && Hud != null)
        {
            Input = Hud._input;
        }
        if (Input == null)
        {
            Input = FindOne<GasSimInput>();
        }
    }

    private static T FindOne<T>() where T : UnityEngine.Object
    {
        try
        {
            var objects = UnityEngine.Object.FindObjectsByType(
                Il2CppType.Of<T>(),
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            if (objects != null && objects.Length > 0)
            {
                return objects[0].Cast<T>();
            }
        }
        catch
        {
        }
        try
        {
            return UnityEngine.Object.FindObjectOfType<T>();
        }
        catch
        {
            return null;
        }
    }

    private static void Patch(Type type, string target, string prefix, string postfix, string finalizer = null)
    {
        MethodInfo method = AccessTools.DeclaredMethod(type, target, (Type[])null, (Type[])null)
            ?? throw new MissingMethodException(type.FullName, target);
        Hooks.Patch(
            (MethodBase)method,
            Hook(prefix),
            Hook(postfix),
            (HarmonyMethod)null,
            Hook(finalizer),
            (HarmonyMethod)null);

        static HarmonyMethod Hook(string name)
        {
            if (name == null)
            {
                return null;
            }
            MethodInfo hook = typeof(RealGasSystemMod).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            if (hook == null)
            {
                throw new MissingMethodException(typeof(RealGasSystemMod).FullName, name);
            }
            return new HarmonyMethod(hook);
        }
    }

    private static bool OverlayPrefix()
    {
        // While one of our modal panels is open, skip the game's overlay so it
        // cannot consume the mouse/keyboard events the panel needs.
        return !Enabled || !(GasInformationPanel.Open || SubstanceLibraryUI.Open);
    }

    private static void HudPrefix(GasSimHud __instance)
    {
        if (!Enabled || __instance == null)
        {
            return;
        }
        Hud = __instance;
        if (__instance._sim != null)
        {
            Sim = __instance._sim;
        }
        if (__instance._input != null)
        {
            Input = __instance._input;
        }

        if (GasContextMenu.Open || GasInformationPanel.Open || SubstanceLibraryUI.Open)
        {
            GUI.enabled = false;
            guiDisabledByUs = true;
        }
        else
        {
            guiDisabledByUs = false;
        }

        if (!string.IsNullOrEmpty(capturePath) && Event.current != null && Event.current.type == EventType.Repaint)
        {
            MelonLogger.Msg("Real Gas System capture prefix: path set, repaint");
            try
            {
                if (captureRT == null || captureRT.width != Screen.width || captureRT.height != Screen.height)
                {
                    if (captureRT != null)
                    {
                        captureRT.Release();
                    }
                    captureRT = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                    captureRT.Create();
                }
                Graphics.SetRenderTarget(captureRT);
                GL.Clear(true, true, new Color(0.018f, 0.027f, 0.038f, 1f));
                captureActive = true;
            }
            catch (Exception ex)
            {
                if (!errorLogged)
                {
                    errorLogged = true;
                    MelonLogger.Warning("Real Gas System capture setup: " + ex.Message);
                }
            }
        }
    }

    private static void HudPostfix(GasSimHud __instance)
    {
        if (!Enabled || __instance == null)
        {
            return;
        }

        try
        {
            hudCalls++;
            if (hudCalls == 1 || hudCalls % 300 == 0)
            {
                MelonLogger.Msg("Real Gas System HUD postfix calls=" + hudCalls
                    + " event=" + (Event.current != null ? Event.current.type.ToString() : "null")
                    + " capture=" + captureActive);
            }
            NativeUi.Ensure(__instance);
            NativeUi.PanelVisible = false;
            NativeUi.ActivePanelRect = default(Rect);

            bool oldEnabled = GUI.enabled;
            int oldDepth = GUI.depth;
            GUI.enabled = true;
            GUI.depth = -1000;

            if (GasContextMenu.Open)
            {
                GasContextMenu.Draw();
                NativeUi.PanelVisible = true;
                NativeUi.ActivePanelRect = GasContextMenu.PanelRect;
            }
            if (SubstanceLibraryUI.Open)
            {
                SubstanceLibraryUI.Draw();
            }
            if (GasInformationPanel.Open)
            {
                GasInformationPanel.Draw();
            }
            NativeUi.DrawToast();

            if (captureActive)
            {
                captureActive = false;
                try
                {
                    RenderTexture.active = captureRT;
                    Texture2D texture = new Texture2D(captureRT.width, captureRT.height, TextureFormat.RGB24, false);
                    texture.ReadPixels(new Rect(0f, 0f, captureRT.width, captureRT.height), 0, 0);
                    texture.Apply();
                    byte[] png = texture.EncodeToPNG();
                    File.WriteAllBytes(capturePath, png);
                    UnityEngine.Object.Destroy(texture);
                    MelonLogger.Msg("Real Gas System screenshot: " + capturePath + " bytes=" + png.Length);
                    capturePath = null;
                }
                catch (Exception ex)
                {
                    if (!errorLogged)
                    {
                        errorLogged = true;
                        MelonLogger.Warning("Real Gas System capture read: " + ex.Message);
                    }
                }
                finally
                {
                    RenderTexture.active = null;
                    Graphics.SetRenderTarget(null);
                }
            }

            GUI.depth = oldDepth;
            GUI.enabled = oldEnabled;
        }
        catch (Exception ex)
        {
            if (!errorLogged)
            {
                errorLogged = true;
                MelonLogger.Error("Real Gas System UI: " + ex);
            }
        }
        finally
        {
            if (guiDisabledByUs)
            {
                GUI.enabled = true;
            }
        }
    }

    private static Exception HudFinalizer(Exception __exception)
    {
        if (guiDisabledByUs)
        {
            GUI.enabled = true;
            guiDisabledByUs = false;
        }
        if (__exception != null && !errorLogged)
        {
            errorLogged = true;
            MelonLogger.Error("Real Gas System OnGUI: " + __exception);
        }
        return __exception;
    }

    private static bool BeforeInput(GasSimInput __instance)
    {
        if (!Enabled || __instance == null)
        {
            return true;
        }

        Input = __instance;
        if (Hud == null)
        {
            Hud = __instance._hud;
        }

        if (GasContextMenu.Open)
        {
            GasContextMenu.HandleInput(__instance);
            return false;
        }
        if (GasInformationPanel.Open || SubstanceLibraryUI.Open)
        {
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
                CloseAll();
                return false;
            }
            try
            {
                bool click = SimInputAdapter.ButtonPressed(SimInputAdapter.Btn.Left) ||
                             SimInputAdapter.ButtonPressed(SimInputAdapter.Btn.Right);
                if (click && NativeUi.ActivePanelRect.width > 0f)
                {
                    Vector2 mouse = SimInputAdapter.MousePosition;
                    Vector2 gui = new Vector2(mouse.x, Screen.height - mouse.y);
                    if (!NativeUi.ActivePanelRect.Contains(gui))
                    {
                        CloseAll();
                        return false;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        if (__instance.textEntry || __instance.searchEntry || __instance.scriptEntry)
        {
            return true;
        }
        if (__instance.probeArmed || __instance.windProbeArmed)
        {
            return true;
        }
        if (Hud != null && Hud.ModalOpen)
        {
            return true;
        }

        try
        {
            Vector2 mouse = SimInputAdapter.MousePosition;
            Vector2 gui = new Vector2(mouse.x, Screen.height - mouse.y);
            if (Hud != null && (Hud.BlocksPointer(mouse) || Hud.OverPanel(gui)))
            {
                return true;
            }
        }
        catch
        {
        }

        try
        {
            if (SimInputAdapter.ButtonPressed(SimInputAdapter.Btn.Right) &&
                GasComponentIntegration.TryGetTarget(__instance, out GasTarget target) &&
                target != null && target.IsPart)
            {
                GasContextMenu.Show(target);
                return false;
            }
        }
        catch (Exception ex)
        {
            if (!errorLogged)
            {
                errorLogged = true;
                MelonLogger.Warning("Real Gas System context menu: " + ex.Message);
            }
        }

        return true;
    }

    private static void InjectorPanelPostfix(GasSimHud __instance)
    {
        if (!Enabled || __instance == null)
        {
            return;
        }
        try
        {
            Generator generator = __instance._injectorEdited;
            if (generator == null)
            {
                return;
            }
            GUIStyle style = __instance._button != null ? __instance._button : GUI.skin.button;
            GUIStyle dim = __instance._dim != null ? __instance._dim : GUI.skin.label;
            GUILayout.Space(4f);
            if (GUILayout.Button("+ GAS", style, GUILayout.Height(24f)))
            {
                SubstanceLibraryUI.OpenLibrary(generator);
            }
            GUILayout.Label(
                NativeUi.Tr("Scientific gas library", "Biblioteca de gases cient\u00EDficos"),
                dim);
        }
        catch (Exception ex)
        {
            if (!errorLogged)
            {
                errorLogged = true;
                MelonLogger.Warning("Real Gas System injector button: " + ex.Message);
            }
        }
    }

    private static void BlocksPointerPostfix(Vector2 screenPosition, ref bool __result)
    {
        if (__result || !Enabled)
        {
            return;
        }
        if (!NativeUi.PanelVisible && !GasContextMenu.Open)
        {
            return;
        }
        if (Contains(NativeUi.ActivePanelRect, screenPosition) ||
            Contains(NativeUi.ActivePanelRect, new Vector2(screenPosition.x, Screen.height - screenPosition.y)) ||
            Contains(GasContextMenu.PanelRect, screenPosition) ||
            Contains(GasContextMenu.PanelRect, new Vector2(screenPosition.x, Screen.height - screenPosition.y)))
        {
            __result = true;
        }
    }

    private static void OverPanelPostfix(Vector2 gui, ref bool __result)
    {
        if (__result || !Enabled)
        {
            return;
        }
        if (!NativeUi.PanelVisible && !GasContextMenu.Open)
        {
            return;
        }
        if (Contains(NativeUi.ActivePanelRect, gui) || Contains(GasContextMenu.PanelRect, gui))
        {
            __result = true;
        }
    }

    private static bool Contains(Rect rect, Vector2 point)
    {
        return rect.width > 0f && rect.height > 0f && rect.Contains(point);
    }
}

