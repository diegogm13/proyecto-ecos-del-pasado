using System.Collections;
using Ecos.Data;
using TMPro;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>Indicaciones de tutorial integradas en la historia (GDD §2). Texto vacío = ocultar.</summary>
    public class TutorialUI : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;

        private Coroutine fade;

        private void Awake() => group.alpha = 0f;
        private void OnEnable() => channels.tutorial.Register(Show);
        private void OnDisable() => channels.tutorial.Unregister(Show);

        private void Show(string message)
        {
            if (!string.IsNullOrEmpty(message)) text.text = message;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeTo(string.IsNullOrEmpty(message) ? 0f : 1f));
        }

        private IEnumerator FadeTo(float target)
        {
            float start = group.alpha;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / 0.3f);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
