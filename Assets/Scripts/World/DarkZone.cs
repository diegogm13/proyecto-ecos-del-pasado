using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ecos.World
{
    /// <summary>
    /// Zona oscura (GDD Zona 3: "la antorcha permite entrar a la cueva"). Al entrar, la luz global baja
    /// hasta casi negro; al salir vuelve a la normal. La antorcha de Emiliano (PlayerTorchLight) ilumina
    /// alrededor mientras está dentro.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DarkZone : MonoBehaviour
    {
        [SerializeField] private Light2D globalLight;
        [SerializeField] private float darkIntensity = 0.08f;
        [SerializeField] private float fadeSeconds = 0.8f;

        private static int playersInside;
        private float normalIntensity = 1f;
        private Coroutine fade;

        public static bool PlayerInside => playersInside > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => playersInside = 0;

        private void Start()
        {
            if (globalLight != null) normalIntensity = globalLight.intensity;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            playersInside++;
            FadeTo(darkIntensity);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            playersInside = Mathf.Max(0, playersInside - 1);
            FadeTo(normalIntensity);
        }

        private void FadeTo(float target)
        {
            if (globalLight == null) return;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(target));
        }

        private IEnumerator Fade(float target)
        {
            float start = globalLight.intensity;
            for (float t = 0f; t < fadeSeconds; t += Time.deltaTime)
            {
                globalLight.intensity = Mathf.Lerp(start, target, t / fadeSeconds);
                yield return null;
            }
            globalLight.intensity = target;
        }
    }
}
