using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.World;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Guion de la Zona 3 (GDD, Acto 2 · segunda mitad): centro ceremonial. El guardián da la antorcha,
    /// el pescador la cuerda, y Aj K'in Balam recibe los tres fragmentos de jade para activar el regreso.
    /// Cuenta los fragmentos a partir del inventario (el primero viene de la Zona 2).
    /// </summary>
    public class Zona3Story : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private NPCDialogue ajKin;
        [SerializeField] private ZoneExit exit;
        [SerializeField] private ItemDefinition jade;

        [Header("Objetivos")]
        [SerializeField] private QuestData antorcha;
        [SerializeField] private QuestData ajKinTalk;
        [SerializeField] private QuestData cuerda;
        [SerializeField] private QuestData fragCueva;
        [SerializeField] private QuestData fragCenote;
        [SerializeField] private QuestData ajFinal;

        [Header("Diálogos de Aj K'in Balam")]
        [SerializeField] private DialogueData ajFinalDialogue;
        [SerializeField] private DialogueData ajRepeat;

        private const int FragmentsNeeded = 3;

        private void OnEnable()
        {
            channels.dialogueFinished.Register(OnDialogueFinished);
            channels.inventory.OnChanged += OnInventoryChanged;
        }

        private void OnDisable()
        {
            channels.dialogueFinished.Unregister(OnDialogueFinished);
            channels.inventory.OnChanged -= OnInventoryChanged;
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
            // Solo para pruebas en el editor: si se abre esta escena directamente, falta el fragmento de la Zona 2.
            if (channels.inventory.Count(jade) == 0)
            {
                channels.inventory.Add(jade, 1);
                Debug.Log("[Ecos] Prueba: se añadió el fragmento de la Zona 2 porque la escena se abrió directamente.");
            }
#endif
            OnInventoryChanged();   // el contador del HUD refleja los fragmentos que ya trae

            channels.quests.Begin(antorcha);
            channels.quests.Begin(ajKinTalk);
            channels.quests.Begin(cuerda);
            channels.Toast("Cuidado: hay soldados en los caminos. Chan, el cazador, está al oeste.");
            yield return null;
        }

        private void OnDialogueFinished(DialogueData d)
        {
            // Entregar los tres fragmentos cierra la zona: se abre la salida al norte.
            if (d != null && d == ajFinalDialogue)
            {
                exit.Unlock();
                channels.Toast("El regreso se activa en el cenote sagrado: sal al norte.");
            }
        }

        // Cada fragmento recogido actualiza el contador del HUD. Cada fragmento cumple su propio objetivo
        // al recogerse (PickupItem), así que el orden cueva/cenote no importa. Con los tres, se vuelve con Aj K'in Balam.
        private bool allFragments;

        private void OnInventoryChanged()
        {
            int fragments = channels.inventory.Count(jade);
            if (channels.jadeFragments != null) channels.jadeFragments.Value = fragments;

            if (allFragments || fragments < FragmentsNeeded || channels.quests.IsCompleted(ajFinal)) return;
            allFragments = true;
            channels.quests.Begin(ajFinal);
            ajKin.SetDialogues(ajFinalDialogue, ajRepeat);
            channels.Toast("Tienes los tres fragmentos. Vuelve con Aj K'in Balam, dentro del templo.");
        }
    }
}
