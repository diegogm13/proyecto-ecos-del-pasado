using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.Enemies;
using Ecos.UI;
using Ecos.World;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Guion de la Zona 4 (GDD Actos 3 y 4): la huida de la aldea al cenote sagrado entre patrullas.
    /// Al llegar, Aj K'in Balam pide unir los fragmentos mientras llegan las tropas del capitán;
    /// Emiliano se despide de Sak Nikte' dejándole la jícara y el jade lo regresa al museo.
    /// </summary>
    public class Zona4Story : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private GameObject sakStart;
        [SerializeField] private FinalAltar altar;
        [SerializeField] private ItemDefinition jade;
        [SerializeField] private ItemDefinition jicara;
        [SerializeField] private GameObject[] reinforcements;
        [SerializeField] private TimeTravelEffect timeTravel;
        [SerializeField] private string finalScene = "Final_Museo";

        [Header("Diálogos")]
        [SerializeField] private DialogueData sakWarning;
        [SerializeField] private DialogueData arrival;
        [SerializeField] private DialogueData farewell;

        [Header("Objetivos")]
        [SerializeField] private QuestData escape;
        [SerializeField] private QuestData uniteFragments;

        private DialogueData lastFinished;

        private void OnEnable()
        {
            channels.dialogueFinished.Register(OnDialogueFinished);
            if (altar != null) altar.Activated += OnAltar;
        }

        private void OnDisable()
        {
            channels.dialogueFinished.Unregister(OnDialogueFinished);
            if (altar != null) altar.Activated -= OnAltar;
        }

        private void Start() => StartCoroutine(Intro());

        private IEnumerator Intro()
        {
            if (SceneLoader.SceneHandlesFadeIn)
            {
                yield return new WaitForSecondsRealtime(0.4f);
                yield return SceneLoader.Fader.FadeTo(0f, 1.5f);
                SceneLoader.ConsumeSceneFadeIn();
            }
            channels.hudVisible?.Raise(true);

#if UNITY_EDITOR
            // Solo para pruebas en el editor: si se abre esta escena directamente, faltan los fragmentos y la jícara.
            int missing = 3 - channels.inventory.Count(jade);
            if (missing > 0) channels.inventory.Add(jade, missing);
            if (!channels.inventory.Has(jicara)) channels.inventory.Add(jicara, 1);
#endif
            if (channels.jadeFragments != null) channels.jadeFragments.Value = channels.inventory.Count(jade);

            yield return new WaitForSeconds(0.5f);
            yield return SayAndWait(sakWarning);
            channels.quests.Begin(escape);
            if (sakStart != null) sakStart.SetActive(false);
            channels.Toast("Sak Nikte' se adelanta por el monte. Cruza la milpa sin que te vean.");
        }

        private IEnumerator SayAndWait(DialogueData d)
        {
            if (d == null) yield break;
            lastFinished = null;
            channels.Say(d);
            while (lastFinished != d) yield return null;
        }

        private void OnDialogueFinished(DialogueData d)
        {
            lastFinished = d;

            if (d == arrival)
            {
                // Llegan las tropas del capitán Gonzalo de Arévalo: el altar ya se puede usar.
                channels.quests.Complete(escape);
                channels.quests.Begin(uniteFragments);
                altar.Ready = true;
                foreach (GameObject s in reinforcements) if (s != null) s.SetActive(true);
                channels.Toast("¡Llegan las tropas del capitán Gonzalo de Arévalo! Une los fragmentos en el altar.");
            }
            else if (d == farewell)
            {
                channels.inventory.Remove(jicara, 1);   // Emiliano le deja la jícara a Sak Nikte'
                channels.quests.Complete(uniteFragments);
                StartCoroutine(ReturnHome());
            }
        }

        // Con los fragmentos unidos, los soldados se detienen y empieza la despedida.
        private void OnAltar()
        {
            foreach (Soldier s in FindObjectsByType<Soldier>(FindObjectsInactive.Exclude)) s.enabled = false;
            foreach (UnityEngine.AI.NavMeshAgent a in FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsInactive.Exclude))
                if (a.isActiveAndEnabled && a.isOnNavMesh) a.isStopped = true;
            channels.Say(farewell);
        }

        private IEnumerator ReturnHome()
        {
            GameplayLock.Push();
            if (timeTravel != null) yield return timeTravel.Play(2.4f);
            GameplayLock.Pop();
            SceneLoader.Load(finalScene, "Presente · Sala maya del museo");
        }
    }
}
