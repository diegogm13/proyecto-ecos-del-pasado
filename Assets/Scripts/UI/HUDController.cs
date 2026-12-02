using System.Collections;
using System.Collections.Generic;
using Ecos.Core;
using Ecos.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// HUD (GDD §9: barras arriba a la izquierda con ícono, objetivo abajo). Solo observa
    /// variables y canales de los ScriptableObjects: ningún sistema de juego conoce al HUD.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private CanvasGroup rootGroup;
        [Tooltip("Barras y progreso: se ocultan en escenas sin supervivencia (el museo).")]
        [SerializeField] private GameObject[] survivalPanels;

        [Header("Barras")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Image thirstFill;

        [Header("Textos")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text jadeText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private CanvasGroup promptGroup;

        [Header("Avisos")]
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private float toastSeconds = 2.4f;

        [Header("Daño")]
        [SerializeField] private Image damageVignette;

        private readonly Queue<string> toasts = new();
        private Coroutine toastRoutine;
        private float vignetteAlpha;

        private void OnEnable()
        {
            channels.health.OnChanged += OnHealth;
            channels.hunger.OnChanged += OnHunger;
            channels.thirst.OnChanged += OnThirst;
            channels.score.OnChanged += OnScore;
            channels.lives.OnChanged += OnLives;
            channels.jadeFragments.OnChanged += OnJade;
            channels.toast.Register(OnToast);
            channels.objective.Register(OnObjective);
            channels.interactPrompt.Register(OnPrompt);
            channels.playerDamaged.Register(OnDamaged);
            if (channels.hudVisible != null) channels.hudVisible.Register(SetVisible);
            bool survival = FindAnyObjectByType<Ecos.Systems.SurvivalSystem>() != null;
            if (survivalPanels != null)
                foreach (GameObject p in survivalPanels) if (p != null) p.SetActive(survival);
            RefreshAll();
        }

        private void SetVisible(bool visible) => StartCoroutine(FadeRoot(visible ? 1f : 0f));

        private IEnumerator FadeRoot(float target)
        {
            if (rootGroup == null) yield break;
            float start = rootGroup.alpha;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                rootGroup.alpha = Mathf.Lerp(start, target, t / 0.5f);
                yield return null;
            }
            rootGroup.alpha = target;
        }

        private void OnDisable()
        {
            channels.health.OnChanged -= OnHealth;
            channels.hunger.OnChanged -= OnHunger;
            channels.thirst.OnChanged -= OnThirst;
            channels.score.OnChanged -= OnScore;
            channels.lives.OnChanged -= OnLives;
            channels.jadeFragments.OnChanged -= OnJade;
            channels.toast.Unregister(OnToast);
            channels.objective.Unregister(OnObjective);
            channels.interactPrompt.Unregister(OnPrompt);
            channels.playerDamaged.Unregister(OnDamaged);
            if (channels.hudVisible != null) channels.hudVisible.Unregister(SetVisible);
        }

        private void RefreshAll()
        {
            OnHealth(channels.health.Value);
            OnHunger(channels.hunger.Value);
            OnThirst(channels.thirst.Value);
            OnScore(channels.score.Value);
            OnLives(channels.lives.Value);
            OnJade(channels.jadeFragments.Value);
            OnPrompt(string.Empty);
            if (toastGroup != null) toastGroup.alpha = 0f;
        }

        private void Update()
        {
            if (damageVignette == null) return;
            // Viñeta roja al recibir daño + pulso permanente con vida baja.
            float low = channels.health.Value < 30f ? 0.25f + Mathf.Sin(Time.time * 5f) * 0.1f : 0f;
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, 0f, Time.deltaTime * 1.5f);
            Color c = damageVignette.color;
            c.a = Mathf.Max(vignetteAlpha, low);
            damageVignette.color = c;
        }

        private void OnHealth(float v) => SetFill(healthFill, v, channels.health.Max);
        private void OnHunger(float v) => SetFill(hungerFill, v, channels.hunger.Max);
        private void OnThirst(float v) => SetFill(thirstFill, v, channels.thirst.Max);
        private void OnScore(int v) { if (scoreText != null) scoreText.text = v.ToString("N0"); }
        private void OnLives(int v) { if (livesText != null) livesText.text = $"x {Mathf.Max(0, v)}"; }
        private void OnJade(int v) { if (jadeText != null) jadeText.text = $"{v}/3"; }
        private void OnObjective(string text) { if (objectiveText != null) objectiveText.text = text; }
        private void OnDamaged() => vignetteAlpha = 0.55f;

        private void OnPrompt(string text)
        {
            if (promptText != null) promptText.text = string.IsNullOrEmpty(text) ? string.Empty : $"<b>[E]</b>  {text}";
            if (promptGroup != null) promptGroup.alpha = string.IsNullOrEmpty(text) ? 0f : 1f;
        }

        private static void SetFill(Image img, float value, float max)
        {
            if (img != null) img.fillAmount = max > 0f ? value / max : 0f;
        }

        private void OnToast(string message)
        {
            toasts.Enqueue(message);
            toastRoutine ??= StartCoroutine(ShowToasts());
        }

        private IEnumerator ShowToasts()
        {
            while (toasts.Count > 0)
            {
                toastText.text = toasts.Dequeue();
                for (float t = 0; t < 0.15f; t += Time.unscaledDeltaTime) { toastGroup.alpha = t / 0.15f; yield return null; }
                toastGroup.alpha = 1f;
                yield return new WaitForSecondsRealtime(toasts.Count > 0 ? toastSeconds * 0.6f : toastSeconds);
                for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { toastGroup.alpha = 1f - t / 0.25f; yield return null; }
                toastGroup.alpha = 0f;
            }
            toastRoutine = null;
        }
    }
}
