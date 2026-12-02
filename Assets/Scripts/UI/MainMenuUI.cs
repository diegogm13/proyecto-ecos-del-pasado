using Ecos.Core;
using Ecos.Data;
using Ecos.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>Menú principal: Iniciar historia, Cómo jugar, Créditos y Salir.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private CharacterStats playerStats;
        [SerializeField] private SurvivalConfig survival;
        [SerializeField] private Button startButton;
        [SerializeField] private Button howToButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private CanvasGroup mainPanel;
        [SerializeField] private CanvasGroup howToPanel;
        [SerializeField] private CanvasGroup creditsPanel;
        [SerializeField] private Button[] backButtons;

        private void Awake()
        {
            startButton.onClick.AddListener(StartStory);
            howToButton.onClick.AddListener(() => Show(howToPanel));
            creditsButton.onClick.AddListener(() => Show(creditsPanel));
            quitButton.onClick.AddListener(Quit);
            foreach (Button b in backButtons) b.onClick.AddListener(() => Show(mainPanel));
        }

        private void Start()
        {
            Time.timeScale = 1f;
            GameplayLock.Clear();
            Show(mainPanel);
        }

        private void StartStory()
        {
            channels.ResetRun(playerStats, survival);
            GameplayDirector.RunInProgress = true;
            // "Iniciar historia" abre la intro narrada; la intro lleva al museo
            SceneLoader.Load(SceneLoader.Exists(SceneLoader.Intro) ? SceneLoader.Intro : SceneLoader.Prologue);
        }

        private void Show(CanvasGroup panel)
        {
            foreach (CanvasGroup g in new[] { mainPanel, howToPanel, creditsPanel })
            {
                bool on = g == panel;
                g.alpha = on ? 1f : 0f;
                g.blocksRaycasts = on;
                g.interactable = on;
            }
            Button first = panel == mainPanel ? startButton : panel.GetComponentInChildren<Button>();
            if (first != null) first.Select();
        }

        private static void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
