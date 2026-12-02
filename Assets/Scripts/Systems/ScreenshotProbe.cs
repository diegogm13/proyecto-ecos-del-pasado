using System;
using System.Collections;
using System.IO;
using Ecos.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ecos.Systems
{
    /// <summary>
    /// Evidencias visuales para los documentos DE y AU. Solo se activa con <c>-ecosShots carpeta</c>:
    /// carga escenas reales, provoca el efecto a documentar (daño, golpe, humo) y guarda capturas PNG.
    /// </summary>
    public class ScreenshotProbe : MonoBehaviour
    {
        private string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-ecosShots");
            if (i < 0 || i + 1 >= args.Length) return;
            Application.runInBackground = true;
            var go = new GameObject("[ScreenshotProbe]");
            DontDestroyOnLoad(go);
            go.AddComponent<ScreenshotProbe>().dir = args[i + 1];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(dir);

            // ── Zona 2: post-processing activo / inactivo, viñeta roja de daño y partículas de golpe ──
            yield return Load("Zona2_Aldea");
            // Junto a una fogata encendida: el bloom se nota en el fuego.
            World.Campfire fire = FindAnyObjectByType<World.Campfire>();
            if (fire != null)
            {
                MovePlayer(fire.transform.position + new Vector3(1.2f, -0.6f, 0f));
                fire.Interact(GameObject.FindWithTag("Player"));
                yield return Wait(3f);
            }
            HideDialogue();
            yield return Shot("01_postproceso_activo");
            Volume volume = FindAnyObjectByType<Volume>();
            if (volume != null) volume.enabled = false;
            yield return Shot("02_postproceso_inactivo");
            if (volume != null) volume.enabled = true;
            yield return Wait(0.5f);

            GameChannels channels = FindChannels();
            channels.playerDamaged.Raise();             // dispara sacudida (Impulse) + viñeta roja
            yield return Wait(0.06f);
            yield return Shot("03_dano_vineta_y_sacudida");
            yield return Wait(1.5f);

            HideDialogue();
            EmitNearPlayer("ParticulasGolpe", new Vector3(0.6f, 0.3f, 0f), 24);
            EmitNearPlayer("ParticulasPolvo", new Vector3(-0.7f, -0.2f, 0f), 24);
            yield return Wait(0.05f);
            yield return Shot("04_particulas_golpe_y_polvo");

            // ── Zona 4: humo negro (partículas en bucle) y soldados con cono de visión ──
            yield return Load("Zona4_Huida");
            HideDialogue();
            yield return Shot("05_zona4_soldados");
            ParticleSystem smoke = Find("HumoNegro");
            if (smoke != null)
            {
                MovePlayer(smoke.transform.position + new Vector3(-1.5f, -1.5f, 0f));
                yield return Wait(3f);
                HideDialogue();
                yield return Shot("06_humo_negro");
            }

            // ── Zona 3: cueva oscura con la luz de la antorcha ──
            yield return Load("Zona3_Centro");
            HideDialogue();
            yield return Shot("07_zona3");

            Application.Quit();
        }

        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return Wait(2.5f);
        }

        private static IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime; Core.GameplayLock.Clear(); yield return null; }
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }

        // Igual que PlayerAttack/PlayerThrow: colocan el sistema en el punto del impacto y llaman Emit().
        private static void EmitNearPlayer(string name, Vector3 offset, int amount)
        {
            GameObject p = GameObject.FindWithTag("Player");
            ParticleSystem ps = Find(name);
            if (p == null || ps == null) return;
            ps.transform.position = p.transform.position + offset;
            ps.Emit(amount);
        }

        // Oculta la caja de diálogo de inicio de zona para que no tape la captura.
        private static void HideDialogue()
        {
            foreach (UI.DialogueUI d in FindObjectsByType<UI.DialogueUI>(FindObjectsInactive.Exclude))
                foreach (CanvasGroup g in d.GetComponentsInChildren<CanvasGroup>()) g.alpha = 0f;
        }

        private static ParticleSystem Find(string name)
        {
            foreach (ParticleSystem ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
                if (ps.name == name) return ps;
            return null;
        }

        private static void MovePlayer(Vector3 pos)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            var body = p.GetComponent<Rigidbody2D>();
            if (body != null) body.position = pos;
            p.transform.position = pos;
        }

        private static GameChannels FindChannels()
        {
            foreach (GameChannels c in Resources.FindObjectsOfTypeAll<GameChannels>()) return c;
            return null;
        }
    }
}
