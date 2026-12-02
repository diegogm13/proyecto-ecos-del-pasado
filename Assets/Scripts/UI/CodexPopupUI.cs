using System.Collections;
using Ecos.Core;
using Ecos.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// "Nueva entrada en el Códice" (GDD §4, viñeta 10): anima una página con el nombre, el uso
    /// y la ficha cultural, y muestra el progreso (p. ej. 1/10). Se cierra con E.
    /// </summary>
    public class CodexPopupUI : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform page;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text usageText;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Image illustration;

        private InputAction submit;
        private bool open;
        private float openedAt;

        private void Awake()
        {
            submit = actions.FindAction("UI/Submit", true);
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            submit.Enable();
            submit.performed += OnSubmit;
            channels.codex.OnDiscovered += Show;
        }

        private void OnDisable()
        {
            submit.performed -= OnSubmit;
            channels.codex.OnDiscovered -= Show;
            if (open) GameplayLock.Pop();
            open = false;
        }

        private void Show(CodexEntry entry)
        {
            titleText.text = entry.title;
            usageText.text = $"<b>Uso:</b> {entry.usage}";
            noteText.text = entry.culturalNote;
            progressText.text = $"Códice  {channels.codex.Discovered.Count}/{channels.codex.Total}";
            illustration.sprite = entry.illustration;
            illustration.enabled = entry.illustration != null;

            channels.AddScore(entry.scoreOnDiscover);
            if (!open) GameplayLock.Push();
            open = true;
            openedAt = Time.unscaledTime;
            group.blocksRaycasts = true;
            StartCoroutine(PageIn());
        }

        private IEnumerator PageIn()
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.35f;
                group.alpha = k;
                page.localScale = new Vector3(Mathf.SmoothStep(0.1f, 1f, k), 1f, 1f); // la página "se abre"
                yield return null;
            }
            group.alpha = 1f;
            page.localScale = Vector3.one;
        }

        private void OnSubmit(InputAction.CallbackContext _)
        {
            if (!open || Time.unscaledTime - openedAt < 0.5f) return;
            open = false;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            GameplayLock.Pop();
        }
    }
}
