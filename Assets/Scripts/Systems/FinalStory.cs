using System.Collections;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Desenlace (GDD §5): Emiliano vuelve a la sala maya del museo, reconoce en las vitrinas la coa,
    /// el metate y la jícara del siglo XVI que le dejó a Sak Nikte', y el juego cierra con una reflexión.
    /// </summary>
    public class FinalStory : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private DialogueData wakeUp;
        [SerializeField] private DialogueData jicaraShowcase;
        [SerializeField] private DialogueData teacher;
        [SerializeField] private QuestData visitShowcases;
        [SerializeField] private string endTitle = "FIN\n<size=45%>Gracias por jugar Ecos del Pasado</size>";

        private DialogueData lastFinished;
        private bool ending;

        private void Awake()
        {
            Time.timeScale = 1f;
            GameplayLock.Clear();
        }

        private void OnEnable() => channels.dialogueFinished.Register(OnDialogueFinished);
        private void OnDisable() => channels.dialogueFinished.Unregister(OnDialogueFinished);

        private void Start() => StartCoroutine(Intro());

        private IEnumerator Intro()
        {
            if (SceneLoader.SceneHandlesFadeIn)
            {
                yield return new WaitForSecondsRealtime(0.4f);
                yield return SceneLoader.Fader.FadeTo(0f, 1.8f);
                SceneLoader.ConsumeSceneFadeIn();
            }
            yield return new WaitForSeconds(0.8f);
            lastFinished = null;
            channels.Say(wakeUp);
            while (lastFinished != wakeUp) yield return null;
            channels.quests.Begin(visitShowcases);
        }

        private void OnDialogueFinished(DialogueData d)
        {
            lastFinished = d;
            if (d == jicaraShowcase && !ending) channels.Say(teacher);
            else if (d == teacher && !ending) StartCoroutine(End());
        }

        private IEnumerator End()
        {
            ending = true;
            channels.quests.Complete(visitShowcases);
            GameplayLock.Push();
            yield return new WaitForSeconds(1.2f);
            GameplayLock.Pop();
            GameplayDirector.RunInProgress = false;   // el menú empieza una partida nueva
            SceneLoader.Load(SceneLoader.MainMenu, endTitle);
        }
    }
}
