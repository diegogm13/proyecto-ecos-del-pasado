using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ecos.Core
{
    /// <summary>
    /// Pantalla de transición persistente (fundidos y tarjetas de título entre escenas).
    /// La crea SceneLoader bajo demanda; ninguna escena necesita contenerla.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private Image overlay;
        private CanvasGroup group;
        private TMP_Text title;

        public bool IsBusy { get; private set; }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();

            var imgGo = new GameObject("Overlay", typeof(RectTransform));
            imgGo.transform.SetParent(transform, false);
            overlay = imgGo.AddComponent<Image>();
            Stretch(overlay.rectTransform);

            var txtGo = new GameObject("Titulo", typeof(RectTransform));
            txtGo.transform.SetParent(transform, false);
            title = txtGo.AddComponent<TextMeshProUGUI>();
            title.alignment = TextAlignmentOptions.Center;
            title.fontSize = 64;
            title.color = new Color(0.95f, 0.92f, 0.8f, 0f);
            Stretch(title.rectTransform);

            SetAlpha(0f);
        }

        public void SetColor(Color c, float alpha)
        {
            overlay.color = new Color(c.r, c.g, c.b, 1f);
            SetAlpha(alpha);
        }

        public IEnumerator FadeTo(float target, float duration)
        {
            float start = group.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
        }

        /// <summary>Fundido a outColor, carga la escena, muestra un título opcional y aparece desde inColor.</summary>
        public IEnumerator Transition(string scene, Color outColor, Color inColor, float fadeOut, float hold,
            float fadeIn, string titleText)
        {
            IsBusy = true;
            overlay.color = outColor;
            yield return FadeTo(1f, fadeOut);

            overlay.color = inColor;
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;

            if (!string.IsNullOrEmpty(titleText))
            {
                title.text = titleText;
                for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { title.alpha = t / 0.6f; yield return null; }
                title.alpha = 1f;
                yield return new WaitForSecondsRealtime(1.6f);
                for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { title.alpha = 1f - t / 0.6f; yield return null; }
                title.alpha = 0f;
            }

            yield return new WaitForSecondsRealtime(hold);
            if (fadeIn > 0f) yield return FadeTo(0f, fadeIn);
            IsBusy = false;
        }

        /// <summary>Muestra un texto centrado sobre la pantalla ya en negro (p. ej. "Bajando por la cuerda…").</summary>
        public IEnumerator ShowTitle(string text, float hold)
        {
            title.text = text;
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { title.alpha = t / 0.35f; yield return null; }
            title.alpha = 1f;
            yield return new WaitForSecondsRealtime(hold);
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { title.alpha = 1f - t / 0.35f; yield return null; }
            title.alpha = 0f;
        }

        private void SetAlpha(float a)
        {
            group.alpha = a;
            group.blocksRaycasts = a > 0.01f;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
