using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Ecos.Data;
using Ecos.Enemies;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ecos.Systems
{
    /// <summary>
    /// Prueba de estrés para el "Análisis de Optimización" (criterio AU). Solo se activa al abrir el
    /// ejecutable con <c>-ecosPerf</c>: carga la Zona 4, la llena con más de 20 soldados, recorre el mapa
    /// de punta a punta y registra cada cuadro con ProfilerRecorder (FPS, CPU, scripts de enemigos,
    /// memoria, GC y batches) en un CSV (<c>-ecosPerfOut ruta.csv</c>). Al terminar cierra el juego.
    /// </summary>
    public class PerformanceProbe : MonoBehaviour
    {
        private const string Scene = "Zona4_Huida";
        private const int TargetSoldiers = 24;
        private float duration = 75f;   // -ecosPerfDur segundos (p. ej. 600 para buscar fugas de memoria)

        private readonly StringBuilder csv = new();
        private readonly List<(string name, ProfilerRecorder rec, double scale)> recorders = new();
        private string outPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-ecosPerf") < 0) return;
            Application.runInBackground = true;   // la prueba sigue aunque la ventana pierda el foco
            var go = new GameObject("[PerformanceProbe]");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<PerformanceProbe>();
            int i = Array.IndexOf(args, "-ecosPerfOut");
            probe.outPath = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "rendimiento.csv");
            int d = Array.IndexOf(args, "-ecosPerfDur");
            if (d >= 0 && d + 1 < args.Length) probe.duration = float.Parse(args[d + 1], CultureInfo.InvariantCulture);
        }

        private void Start() => StartCoroutine(Run());

        private void Add(string column, ProfilerCategory category, string stat, double scale)
        {
            ProfilerRecorder r = ProfilerRecorder.StartNew(category, stat, 4);
            recorders.Add((column, r, scale));
        }

        private IEnumerator Run()
        {
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return new WaitForSeconds(2f);

            // ── Estrés: copias de los soldados de patrulla hasta llegar a 24, repartidas sobre la NavMesh ──
            var soldiers = new List<Soldier>(FindObjectsByType<Soldier>(FindObjectsInactive.Exclude));
            int baseCount = soldiers.Count;
            for (int n = 0; soldiers.Count < TargetSoldiers && baseCount > 0; n++)
            {
                Soldier src = soldiers[n % baseCount];
                Vector3 pos = src.transform.position + new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-3f, 3f), 0f);
                if (!NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                Soldier copy = Instantiate(src, hit.position, Quaternion.identity, src.transform.parent);
                soldiers.Add(copy);
            }

            // ── Contadores del Profiler (ns → ms, bytes → MB) ──
            Add("cpu_hilo_principal_ms", ProfilerCategory.Internal, "Main Thread", 1e-6);
            Add("scripts_update_ms", ProfilerCategory.Scripts, "BehaviourUpdate", 1e-6);
            Add("soldados_ms", ProfilerCategory.Scripts, "Ecos.Soldier.Update", 1e-6);
            Add("percepcion_ms", ProfilerCategory.Scripts, "Ecos.Soldier.Percepcion", 1e-6);
            Add("navmesh_ms", ProfilerCategory.Ai, "NavMeshManager", 1e-6);
            Add("fisica2d_ms", ProfilerCategory.Physics, "Physics2D.Simulate", 1e-6);
            Add("gc_asignado_kb", ProfilerCategory.Memory, "GC Allocated In Frame", 1.0 / 1024);
            Add("memoria_total_mb", ProfilerCategory.Memory, "Total Used Memory", 1.0 / (1024 * 1024));
            Add("memoria_gc_mb", ProfilerCategory.Memory, "GC Used Memory", 1.0 / (1024 * 1024));
            Add("setpass", ProfilerCategory.Render, "SetPass Calls Count", 1);
            Add("draw_calls_srp", ProfilerCategory.Render, "SRP Batcher Draw Calls Count", 1);
            Add("draw_calls_std", ProfilerCategory.Render, "Standard Draw Calls Count", 1);
            Add("triangulos", ProfilerCategory.Render, "Triangles Count", 1);
            WriteAvailableRenderCounters();

            // Los valores se guardan en un búfer reservado al inicio y se escriben al final: la sonda no genera
            // basura durante la prueba, así que la columna gc_asignado_kb mide solo al juego.
            cols = 3 + recorders.Count;
            buffer = new float[(int)(duration * 75f + 600) * cols];

            csv.Append("t,dt_ms,fps,soldados");
            foreach (var r in recorders) csv.Append(',').Append(r.name);
            csv.AppendLine();

            // ── Recorrido: Emiliano cruza la zona de oeste a este; no muere para que la prueba sea completa ──
            GameObject player = GameObject.FindWithTag("Player");
            var body = player != null ? player.GetComponent<Rigidbody2D>() : null;
            GameChannels channels = FindChannels();
            int gc0 = GC.CollectionCount(0);
            float t = 0f;   // suma de cuadros reales: una pausa de la ventana no acorta la prueba
            while (t < duration && (frames + 1) * cols <= buffer.Length)
            {
                t += Time.unscaledDeltaTime;
                if (body != null) body.MovePosition(new Vector2(Mathf.Lerp(3f, 68f, Mathf.PingPong(t / 75f, 1f)), 9.5f + Mathf.Sin(t * 0.7f) * 2.5f));
                if (channels != null)
                {
                    channels.health.Value = 100f; channels.hunger.Value = 100f; channels.thirst.Value = 100f;
                }
                Core.GameplayLock.Clear();
                yield return null;
                Record(t);
            }
            for (int f = 0; f < frames; f++) WriteRow(f, soldiers.Count);
            int gcCollections = GC.CollectionCount(0) - gc0;

            csv.AppendLine($"# recolecciones_gc_gen0,{gcCollections}");
            csv.AppendLine($"# duracion_s,{duration.ToString(CultureInfo.InvariantCulture)}");
            csv.AppendLine($"# atlas_en_uso,{AtlasInfo()}");
            csv.AppendLine($"# resolucion,{Screen.width}x{Screen.height}");
            csv.AppendLine($"# vsync,{QualitySettings.vSyncCount}");
            csv.AppendLine($"# cpu,{SystemInfo.processorType.Replace(',', ' ')}");
            csv.AppendLine($"# gpu,{SystemInfo.graphicsDeviceName.Replace(',', ' ')}");
            csv.AppendLine($"# ram_mb,{SystemInfo.systemMemorySize}");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, csv.ToString());
            foreach (var r in recorders) r.rec.Dispose();
            Application.Quit();
        }

        private float[] buffer;
        private int cols;
        private int frames;

        // Sin asignaciones: solo copia números al búfer.
        private void Record(float t)
        {
            int o = frames * cols;
            float dt = Time.unscaledDeltaTime;
            buffer[o] = t;
            buffer[o + 1] = dt * 1000f;
            buffer[o + 2] = 1f / Mathf.Max(0.0001f, dt);
            for (int i = 0; i < recorders.Count; i++)
            {
                ProfilerRecorder r = recorders[i].rec;
                buffer[o + 3 + i] = r.Valid ? (float)(r.LastValue * recorders[i].scale) : -1f;
            }
            frames++;
        }

        private void WriteRow(int f, int soldiers)
        {
            int o = f * cols;
            csv.Append(buffer[o].ToString("F3", CultureInfo.InvariantCulture)).Append(',')
               .Append(buffer[o + 1].ToString("F3", CultureInfo.InvariantCulture)).Append(',')
               .Append(buffer[o + 2].ToString("F1", CultureInfo.InvariantCulture)).Append(',')
               .Append(soldiers);
            for (int i = 0; i < recorders.Count; i++)
                csv.Append(',').Append(buffer[o + 3 + i].ToString("F3", CultureInfo.InvariantCulture));
            csv.AppendLine();
        }

        // ¿Los sprites de los personajes vienen de un Sprite Atlas? (textura empaquetada "sactx-...")
        private static string AtlasInfo()
        {
            Soldier s = FindAnyObjectByType<Soldier>();
            SpriteRenderer sr = s != null ? s.GetComponentInChildren<SpriteRenderer>() : null;
            if (sr == null || sr.sprite == null) return "desconocido";
            return $"{sr.sprite.packed} ({sr.sprite.texture.name} {sr.sprite.texture.width}x{sr.sprite.texture.height})";
        }

        // Lista de contadores de render disponibles en esta build (para documentar qué se pudo medir).
        private void WriteAvailableRenderCounters()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var sb = new StringBuilder();
            foreach (ProfilerRecorderHandle h in handles)
            {
                ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
                if (d.Category == ProfilerCategory.Render || d.Category == ProfilerCategory.Memory) sb.AppendLine($"{d.Category.Name};{d.Name}");
            }
            File.WriteAllText(Path.ChangeExtension(outPath, ".contadores.txt"), sb.ToString());
        }

        private static GameChannels FindChannels()
        {
            foreach (GameChannels c in Resources.FindObjectsOfTypeAll<GameChannels>()) return c;
            return null;
        }
    }
}
