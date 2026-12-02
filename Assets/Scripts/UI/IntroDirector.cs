using System.Collections;
using Ecos.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// Intro narrada al iniciar la historia (estilo Deltarune): una ilustración por cuadro y un texto
    /// que aparece letra por letra con un "tic". Cuenta por qué el jade llevó a Emiliano al pasado.
    /// E adelanta el texto o pasa al siguiente cuadro; Esc salta toda la intro.
    /// </summary>
    public class IntroDirector : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private Image panel;
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private TMP_Text text;
        [SerializeField] private CanvasGroup textGroup;
        [SerializeField] private Sprite[] panels;
        [TextArea(2, 4)] [SerializeField] private string[] lines;

        [Header("Sonido")]
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource tickSource;
        [SerializeField] private AudioClip tick;
        [SerializeField] private float musicVolume = 0.5f;

        [Header("Ritmo")]
        [SerializeField] private float charactersPerSecond = 30f;
        [SerializeField] private float holdSeconds = 4f;
        [SerializeField] private string nextScene = SceneLoader.Prologue;

        private InputAction submit, cancel;
        private bool advance, skip, leaving;

        private void Awake()
        {
            submit = actions.FindAction("UI/Submit", true);
            cancel = actions.FindAction("UI/Cancel", true);
            panelGroup.alpha = 0f;
            textGroup.alpha = 0f;
            text.text = string.Empty;
        }

        private void OnEnable()
        {
            submit.Enable();
            cancel.Enable();
            submit.performed += OnSubmit;
            cancel.performed += OnCancel;
        }

        private void OnDisable()
        {
            submit.performed -= OnSubmit;
            cancel.performed -= OnCancel;
        }

        private void OnSubmit(InputAction.CallbackContext _) => advance = true;
        private void OnCancel(InputAction.CallbackContext _) => skip = true;

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            if (music != null) { music.volume = 0f; music.Play(); StartCoroutine(FadeMusic(musicVolume, 2f)); }
            yield return new WaitForSecondsRealtime(0.8f);

            for (int i = 0; i < panels.Length && !skip; i++)
            {
                panel.sprite = panels[i];
                text.text = string.Empty;
                yield return Fade(panelGroup, 1f, 0.8f);
                textGroup.alpha = 1f;
                yield return Type(i < lines.Length ? lines[i] : string.Empty);
                yield return WaitForAdvance(holdSeconds);
                yield return Fade(panelGroup, 0f, 0.6f, textGroup);
            }
            yield return Leave();
        }

        private IEnumerator Type(string line)
        {
            text.text = line;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            float shown = 0f;
            int lastTick = -2;
            advance = false;
            while (shown < total && !skip)
            {
                if (advance) break;   // E muestra el texto completo de una vez
                shown += Time.unscaledDeltaTime * charactersPerSecond;
                int visible = Mathf.Min(total, (int)shown);
                text.maxVisibleCharacters = visible;
                if (visible > 0 && visible - lastTick >= 2 && !char.IsWhiteSpace(text.textInfo.characterInfo[visible - 1].character))
                {
                    lastTick = visible;
                    if (tickSource != null && tick != null) tickSource.PlayOneShot(tick, 0.6f);
                }
                yield return null;
            }
            text.maxVisibleCharacters = int.MaxValue;
            advance = false;
        }

        private IEnumerator WaitForAdvance(float seconds)
        {
            advance = false;
            for (float t = 0f; t < seconds && !advance && !skip; t += Time.unscaledDeltaTime) yield return null;
            advance = false;
        }

        private static IEnumerator Fade(CanvasGroup group, float target, float seconds, CanvasGroup also = null)
        {
            float start = group.alpha;
            float startAlso = also != null ? also.alpha : 0f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                group.alpha = Mathf.Lerp(start, target, k);
                if (also != null) also.alpha = Mathf.Lerp(startAlso, target, k);
                yield return null;
            }
            group.alpha = target;
            if (also != null) also.alpha = target;
        }

        private IEnumerator FadeMusic(float target, float seconds)
        {
            if (music == null) yield break;
            float start = music.volume;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                music.volume = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            music.volume = target;
        }

        private IEnumerator Leave()
        {
            if (leaving) yield break;
            leaving = true;
            StartCoroutine(FadeMusic(0f, 1.2f));
            yield return Fade(panelGroup, 0f, 0.4f, textGroup);
            SceneLoader.Load(nextScene);
        }
    }
}
