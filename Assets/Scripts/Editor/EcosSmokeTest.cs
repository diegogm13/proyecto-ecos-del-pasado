using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Ecos.Core;
using Ecos.Data;
using Ecos.Enemies;
using Ecos.Player;
using Ecos.Systems;
using Ecos.UI;
using Ecos.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ecos.EditorTools
{
    /// <summary>
    /// Prueba de humo automatizada del flujo jugable: Menú → Museo → Zona 1 (jícara, Sak Nikte', Códice,
    /// agua, fogata, salida y serpiente). Corre en Play Mode desde la línea de comandos, registra cualquier
    /// error de la Consola y guarda capturas con la interfaz en Captures/Smoke_*.png.
    /// Uso: Unity -batchmode -projectPath ... -executeMethod Ecos.EditorTools.EcosSmokeTest.Run
    /// </summary>
    public static class EcosSmokeTest
    {
        private static readonly List<string> errors = new();
        private static readonly StringBuilder report = new();
        private static int step;
        private static double stepStart;
        private static double lastAction;
        private static double startTime;
        private static float healthBeforeSnake;

        private const double Timeout = 240;

        public static void Run()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Directory.CreateDirectory("Captures");
            errors.Clear();
            report.Clear();
            step = 0;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            startTime = EditorApplication.timeSinceStartup;
            stepStart = startTime;
            EditorApplication.isPlaying = true;
        }

        private static void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"{type}: {condition}\n{stack}");
        }

        private static void Log(string msg)
        {
            string line = $"[{EditorApplication.timeSinceStartup - startTime,6:0.0}s] {msg}";
            report.AppendLine(line);
            Debug.Log("[Smoke] " + msg);
        }

        private static double Elapsed => EditorApplication.timeSinceStartup - stepStart;

        private static void Next(string msg)
        {
            Log($"OK paso {step}: {msg}");
            step++;
            stepStart = EditorApplication.timeSinceStartup;
        }

        private static void Fail(string msg)
        {
            errors.Add("FALLO: " + msg);
            Finish();
        }

        private static GameChannels Ch => AssetDatabase.LoadAssetAtPath<GameChannels>("Assets/Data/GC_Canales.asset");
        private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
        private static GameObject Player => GameObject.FindWithTag("Player");

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (EditorApplication.timeSinceStartup - startTime > Timeout) { Fail($"tiempo agotado en el paso {step}"); return; }
            if (SceneLoader.IsLoading) return;

            try { RunStep(); }
            catch (Exception e) { Fail($"excepción en el paso {step}: {e}"); }
        }

        private static void RunStep()
        {
            string scene = SceneManager.GetActiveScene().name;
            switch (step)
            {
                case 0: // Menú principal
                    if (Elapsed < 1.5) return;
                    Capture("Smoke_01_Menu");
                    Find<MainMenuUI>();
                    GameObject.Find("BotonIniciarHistoria").GetComponent<Button>().onClick.Invoke();
                    Next("menú principal → Iniciar historia");
                    break;

                case 1: // Museo: la maestra presenta la tarea y aparece el objetivo con su marcador
                    if (scene != "Prologo_Museo" || Elapsed < 2) return;
                    if (DialogueOpen()) { if (!captured1) { Capture("Smoke_02a_Maestra"); captured1 = true; } AdvanceAllDialogue(); return; }
                    if (!Ch.quests.IsActive(Quest("QS_Museo_Jade"))) return;
                    Capture("Smoke_02_Museo");
                    MuseumVitrina vitrina = Find<MuseumVitrina>();
                    Teleport(vitrina.transform.position + Vector3.down * 1.2f);
                    Next("museo cargado; Emiliano junto a la vitrina del jade");
                    break;

                case 2: // Placa y pensamiento
                    if (Elapsed < 1.2) return;
                    if (DialogueOpen()) { Capture("Smoke_03_Placa"); AdvanceAllDialogue(); return; }
                    if (Elapsed < 3) return;
                    Find<MuseumVitrina>().Interact(Player);
                    Next("E sobre la vitrina: glifo cian y viaje en el tiempo");
                    break;

                case 3: // Viaje → Zona 1
                    if (Elapsed > 2.6 && Elapsed < 2.8) Capture("Smoke_04_ViajeTiempo");
                    if (scene != "Zona1_Selva") return;
                    Next("Zona1_Selva cargada tras el viaje en el tiempo");
                    break;

                case 4: // Despertar: esperar el diálogo y avanzarlo
                    if (DialogueOpen())
                    {
                        if (Elapsed > 1.0 && !captured4) { Capture("Smoke_05_Despertar"); captured4 = true; }
                        AdvanceAllDialogue();
                        return;
                    }
                    if (!Ch.quests.IsActive(Quest("QS_EncuentraAgua"))) return;
                    Next("despertar completado; objetivo 'Encuentra agua' activo");
                    break;

                case 5: // Recoger la jícara "???"
                    if (Elapsed < 1) return;
                    PickupItem jicaraPickup = Object.FindObjectsByType<PickupItem>(FindObjectsSortMode.None)
                        .First(p => p.Item.id == "jicara");
                    Teleport(jicaraPickup.transform.position);
                    jicaraPickup.Interact(Player);
                    if (!Ch.inventory.Has(Item("Jicara"))) { Fail("la jícara no entró al inventario"); return; }
                    if (Ch.codex.IsKnown(Item("Jicara"))) { Fail("la jícara debía ser desconocida (???)"); return; }
                    string useMsg = ItemUseService.Use(Ch.inventory.Find(Item("Jicara")), Ch);
                    Log($"Usar objeto desconocido → \"{useMsg}\"");
                    Next("jícara recogida como ???; no se puede usar");
                    break;

                case 6: // Hablar con Sak Nikte'
                    if (Elapsed < 1) return;
                    NPCDialogue sak = Find<NPCDialogue>();
                    Teleport(sak.transform.position + Vector3.left * 0.9f);
                    sak.Interact(Player);
                    Next("conversación con Sak Nikte' iniciada");
                    break;

                case 7:
                    if (DialogueOpen())
                    {
                        if (Elapsed > 0.8 && !captured7) { Capture("Smoke_06_SakNikte"); captured7 = true; }
                        AdvanceAllDialogue();
                        return;
                    }
                    if (!Ch.codex.IsKnown(Item("Jicara"))) return;
                    Next("Códice: jícara identificada");
                    break;

                case 8: // Cerrar el Códice
                    if (Elapsed < 1.2) return;
                    if (!captured8) { Capture("Smoke_07_Codice"); captured8 = true; }
                    Invoke(Find<CodexPopupUI>(), "OnSubmit");
                    if (GameplayLock.IsLocked) return;
                    Next($"página del Códice cerrada ({Ch.codex.Discovered.Count}/{Ch.codex.Total})");
                    break;

                case 9: // Beber, llenar y usar la jícara
                    if (Elapsed < 0.5) return;
                    WaterSource water = Find<WaterSource>();
                    water.Interact(Player);
                    ItemStack j = Ch.inventory.Find(Item("Jicara"));
                    if (j.charges != 3) { Fail($"la jícara debía llenarse a 3 tragos (tiene {j.charges})"); return; }
                    float before = Ch.thirst.Value;
                    Ch.thirst.Value = 40f;
                    Log($"Usar jícara → \"{ItemUseService.Use(j, Ch)}\" (sed 40 → {Ch.thirst.Value:0})");
                    if (j.charges != 2) { Fail("la jícara no gastó un trago"); return; }
                    Next("agua del cenote: jícara llena y usable");
                    break;

                case 10: // Inventario abierto (captura)
                    if (Elapsed < 0.3) return;
                    InventoryUI inv = Find<InventoryUI>();
                    Invoke(inv, "SetOpen", true, false);
                    Capture("Smoke_08_Inventario");
                    Invoke(inv, "SetOpen", false, false);
                    Next("inventario y Códice visibles");
                    break;

                case 11: // Fogata → Sak propone ir a la aldea
                    if (Elapsed < 0.5) return;
                    Campfire fire = Find<Campfire>();
                    Teleport(fire.transform.position + Vector3.down * 0.8f);
                    fire.Interact(Player);
                    Next("fogata: partida guardada");
                    break;

                case 12:
                    if (DialogueOpen()) { AdvanceAllDialogue(); return; }
                    if (!Ch.quests.IsActive(Quest("QS_SigueSak"))) { if (Elapsed > 6) Fail("no se activó 'Sigue a Sak Nikte''"); return; }
                    healthBeforeSnake = Find<NPCWalker>().transform.position.y;
                    Next("objetivo 'Sigue a Sak Nikte' a la aldea' activo");
                    break;

                case 13: // Sak camina (seguida por el jugador)
                    Teleport(Find<NPCWalker>().transform.position + Vector3.down * 1.2f);
                    if (Elapsed < 3) return;
                    float moved = Find<NPCWalker>().transform.position.y - healthBeforeSnake;
                    if (moved < 0.5f) { Fail($"Sak Nikte' no avanzó por el sacbé ({moved:0.00})"); return; }
                    Capture("Smoke_09_Guia");
                    Next($"Sak Nikte' guía por el sacbé (avanzó {moved:0.0} u)");
                    break;

                case 14: // Serpiente: primero el aviso visible a distancia
                    Teleport(Find<Snake>().transform.position + Vector3.left * 2.2f);
                    Next("jugador cerca de la hierba alta (zona de aviso)");
                    break;

                case 15:
                    if (Elapsed < 0.8) return;
                    Capture("Smoke_10a_AvisoSerpiente");
                    healthBeforeSnake = Ch.health.Value;
                    Teleport(Find<Snake>().transform.position + Vector3.left * 0.6f);
                    Next("aviso: hierba agitada y ojos visibles; el jugador se acerca más");
                    break;

                case 16:
                    if (Elapsed < 1.5) return;
                    float lost = healthBeforeSnake - Ch.health.Value;
                    if (lost < 9f) { Fail($"la serpiente debía quitar 10 de vida (quitó {lost:0.0})"); return; }
                    Capture("Smoke_10_Serpiente");
                    Next($"la serpiente mordió (-{lost:0}) y huyó");
                    break;

                default:
                    Finish();
                    break;
            }
        }

        private static bool captured1, captured4, captured7, captured8;

        // ───────────────── Utilidades ─────────────────

        private static ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"Assets/Data/Items/IT_{id}.asset");
        private static QuestData Quest(string id) => AssetDatabase.LoadAssetAtPath<QuestData>($"Assets/Data/Quests/{id}.asset");

        private static void Teleport(Vector3 pos)
        {
            PlayerMovement2D m = Player.GetComponent<PlayerMovement2D>();
            m.Teleport(pos);
        }

        private static bool DialogueOpen()
        {
            DialogueUI d = Find<DialogueUI>();
            return d != null && d.IsOpen;
        }

        private static void AdvanceAllDialogue()
        {
            if (EditorApplication.timeSinceStartup - lastAction < 0.45) return;
            lastAction = EditorApplication.timeSinceStartup;
            Invoke(Find<DialogueUI>(), "OnSubmit");
        }

        private static void Invoke(object target, string method, params object[] args)
        {
            MethodInfo mi = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            ParameterInfo[] ps = mi.GetParameters();
            object[] call = ps.Length == args.Length ? args : ps.Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
            mi.Invoke(target, call);
        }

        /// <summary>Renderiza la cámara principal con la interfaz incluida (los Canvas pasan temporalmente a modo cámara).</summary>
        private static void Capture(string name)
        {
            Camera main = Camera.main;
            if (main == null) return;
            var go = new GameObject("CapturaHumo");
            Camera cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.orthographicSize = main.orthographic ? 7.03f : main.orthographicSize;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;

            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            var modes = canvases.Select(c => c.renderMode).ToArray();
            foreach (Canvas c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f + (100 - c.sortingOrder) * 0.001f;
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"Captures/{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null;

            for (int i = 0; i < canvases.Length; i++) canvases[i].renderMode = modes[i];
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            report.AppendLine();
            report.AppendLine(errors.Count == 0 ? "RESULTADO: CORRECTO (sin errores en la Consola)" : $"RESULTADO: {errors.Count} ERROR(ES)");
            foreach (string e in errors) report.AppendLine("  " + e);
            File.WriteAllText("Captures/Smoke_Reporte.txt", report.ToString());
            Debug.Log("[Smoke] " + (errors.Count == 0 ? "CORRECTO" : "CON ERRORES"));
            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
        }
    }
}
