using System.Collections;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ecos.Systems
{
    /// <summary>
    /// Arranque de cada escena jugable: fija el objetivo inicial y, si la escena se abre
    /// directamente desde el Editor, inicia una partida limpia. También resuelve el Game Over.
    /// </summary>
    public class GameplayDirector : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private CharacterStats playerStats;
        [SerializeField] private SurvivalConfig survival;
        [SerializeField] private string zoneTitle = "Zona 1 · Selva y cenote";
        [TextArea] [SerializeField] private string initialObjective = "Encuentra agua";
        [SerializeField] private string gameOverScene = "GameOver";

        // Verdadero cuando la partida empezó desde el menú (lo marca el flujo de escenas).
        public static bool RunInProgress { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => RunInProgress = false;

        // Awake corre antes que cualquier Start: los guiones de zona pueden bloquear el control en su Start.
        private void Awake()
        {
            GameplayLock.Clear();
            Time.timeScale = 1f;

            if (!RunInProgress)
            {
                channels.ResetRun(playerStats, survival);
                RunInProgress = true;
            }
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(initialObjective)) channels.objective.Raise(initialObjective);
            if (!string.IsNullOrEmpty(zoneTitle)) channels.Toast(zoneTitle);
        }

        private void OnEnable() => channels.gameOver.Register(OnGameOver);
        private void OnDisable() => channels.gameOver.Unregister(OnGameOver);

        private void OnGameOver() => StartCoroutine(LoadGameOver());

        private IEnumerator LoadGameOver()
        {
            channels.Toast("Sin intentos… la expedición termina.");
            yield return new WaitForSecondsRealtime(2f);
            RunInProgress = false;
            bool exists = Application.CanStreamedLevelBeLoaded(gameOverScene);
            SceneManager.LoadScene(exists ? gameOverScene : SceneManager.GetActiveScene().name);
        }
    }
}
