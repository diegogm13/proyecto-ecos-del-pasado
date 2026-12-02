using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.World;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Guion de la Zona 2 (GDD, Acto 2 · primera mitad): la aldea y la milpa.
    /// El campesino da el primer fragmento de jade cuando Emiliano le trae 3 camotes de la milpa.
    /// Reacciona a canales de evento; no controla los sistemas por dentro.
    /// </summary>
    public class Zona2Story : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private NPCDialogue campesino;
        [SerializeField] private ZoneExit exit;
        [SerializeField] private ItemDefinition camote;

        [Header("Diálogos del campesino")]
        [SerializeField] private DialogueData campesinoFirst;      // primera vez: enseña la coa y da la misión
        [SerializeField] private DialogueData campesinoReward;     // con 3 camotes: entrega el jade
        [SerializeField] private DialogueData campesinoReminder;   // mientras tanto: recordatorio

        [Header("Objetivos")]
        [SerializeField] private QuestData confidence;
        [SerializeField] private QuestData helpFarmer;
        [SerializeField] private QuestData deliverCamotes;
        [SerializeField] private QuestData takeJadeNorth;

        private const int CamotesNeeded = 3;
        private bool camotesReady;

        private void OnEnable()
        {
            channels.dialogueFinished.Register(OnDialogueFinished);
            channels.inventory.OnChanged += CheckCamotes;
        }

        private void OnDisable()
        {
            channels.dialogueFinished.Unregister(OnDialogueFinished);
            channels.inventory.OnChanged -= CheckCamotes;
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
            channels.quests.Begin(confidence);
            channels.tutorial?.Raise("Habla con la gente de la aldea  ·  <b>E</b> para interactuar");
            yield return new WaitForSeconds(5f);
            channels.tutorial?.Raise(string.Empty);
        }

        private void OnDialogueFinished(DialogueData d)
        {
            if (d == campesinoFirst)
            {
                CheckCamotes(); // por si ya traía los camotes antes de hablar con él
            }
            else if (d == campesinoReward)
            {
                // Entrega del primer fragmento de jade (el objeto lo añade DialogueUI)
                channels.jadeFragments?.Add(1);
                channels.inventory.Remove(camote, CamotesNeeded);
                channels.quests.Complete(confidence);
                channels.quests.Begin(takeJadeNorth);
                exit.Unlock();
                channels.Toast("Lleva el jade al norte: el sacerdote Aj K'in Balam te espera.");
            }
        }

        // Cuando el jugador ya tiene 3 camotes y la misión de la milpa está activa, el campesino
        // cambia su conversación a la entrega del jade.
        private void CheckCamotes()
        {
            if (camotesReady || !channels.quests.IsActive(helpFarmer)) return;
            if (channels.inventory.Count(camote) < CamotesNeeded) return;

            camotesReady = true;
            channels.quests.Complete(helpFarmer);       // recoger los 3 camotes cumple la misión de la milpa
            channels.quests.Begin(deliverCamotes);      // siguiente objetivo: entregarlos (la flecha va al campesino)
            campesino.SetDialogues(campesinoReward, campesinoReminder);
            channels.Toast("Tienes los 3 camotes. Vuelve con el campesino.");
        }
    }
}
