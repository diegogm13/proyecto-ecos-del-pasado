using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// Viñeta 03: anillos cian y violeta (colores reservados para el viaje en el tiempo)
    /// que llenan la pantalla antes del fundido a blanco.
    /// </summary>
    public class TimeTravelEffect : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image[] rings;
        [SerializeField] private Image flash;
        [SerializeField] private AudioClip travelSound;   // zumbido que crece, barrido brillante y destello

        private static readonly Color Cyan = new(0.31f, 0.89f, 0.94f);
        private static readonly Color Violet = new(0.55f, 0.36f, 0.84f);

        private void Awake() => group.alpha = 0f;

        public IEnumerator Play(float duration = 2.2f)
        {
            group.alpha = 1f;
            if (travelSound != null)
            {
                // Sobrevive al cambio de escena: el destello final suena ya en la escena siguiente.
                var sound = new GameObject("SonidoViajeEnElTiempo");
                DontDestroyOnLoad(sound);
                sound.AddComponent<AudioSource>().PlayOneShot(travelSound, 0.9f);
                Destroy(sound, travelSound.length + 0.2f);
            }
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                for (int i = 0; i < rings.Length; i++)
                {
                    float phase = Mathf.Repeat(k * 2.2f + i / (float)rings.Length, 1f);
                    float scale = Mathf.Lerp(0.2f, 9f, phase * phase);
                    rings[i].rectTransform.localScale = Vector3.one * scale;
                    rings[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * k * 220f);
                    Color c = i % 2 == 0 ? Cyan : Violet;
                    c.a = (1f - phase) * Mathf.Clamp01(k * 3f);
                    rings[i].color = c;
                }
                Color f = Color.white;
                f.a = Mathf.Clamp01((k - 0.7f) / 0.3f);
                flash.color = f;
                yield return null;
            }
            flash.color = Color.white;
        }
    }
}
