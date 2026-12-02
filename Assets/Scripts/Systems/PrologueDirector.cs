using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Escena 1 · Museo, sala maya (presente). La maestra presenta la tarea y señala el jade del fondo;
    /// el objetivo y el marcador guían al jugador hasta la vitrina. Sin barras de supervivencia.
    /// </summary>
    public class PrologueDirector : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private CharacterStats playerStats;
        [SerializeField] private SurvivalConfig survival;
        [SerializeField] private PlayerMovement2D player;
        [SerializeField] private DialogueData intro;
        [SerializeField] private QuestData findJade;

        private DialogueData lastFinished;

        private void Awake()
        {
            Time.timeScale = 1f;
            GameplayLock.Clear();
            if (!GameplayDirector.RunInProgress)
            {
                channels.ResetRun(playerStats, survival);
                GameplayDirector.RunInProgress = true;
            }
        }

        private void OnEnable() => channels.dialogueFinished.Register(OnFinished);
        private void OnDisable() => channels.dialogueFinished.Unregister(OnFinished);
        private void OnFinished(DialogueData d) => lastFinished = d;

        private void Start() => StartCoroutine(Sequence());

        private IEnumerator Sequence()
        {
            yield return new WaitForSeconds(1f);
            if (intro != null)
            {
                channels.Say(intro);
                while (lastFinished != intro) yield return null;
            }

            channels.quests.Begin(findJade);
            channels.tutorial?.Raise("Usa  <b>W A S D</b>  para moverte  ·  <b>E</b>  para interactuar  ·  Sigue la flecha amarilla");
            while (!player.IsMoving) yield return null;
            yield return new WaitForSeconds(3f);
            channels.tutorial?.Raise(string.Empty);
        }
    }
}
