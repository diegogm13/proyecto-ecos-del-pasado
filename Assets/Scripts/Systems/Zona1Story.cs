using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.Player;
using Ecos.World;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Guion de la Zona 1 (storyboard viñetas 04–12): despertar, tutorial, encuentro con Sak Nikte',
    /// fogata y salida hacia la aldea. Reacciona a canales de evento; no controla los sistemas por dentro.
    /// </summary>
    public class Zona1Story : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerMovement2D player;
        [SerializeField] private Transform playerVisual;
        [SerializeField] private NPCDialogue sak;
        [SerializeField] private NPCWalker sakWalker;
        [SerializeField] private ZoneExit exit;

        [Header("Diálogos")]
        [SerializeField] private DialogueData wakeUp;
        [SerializeField] private DialogueData thirsty;
        [SerializeField] private DialogueData sakToVillage;
        [SerializeField] private DialogueData sakOnTheWay;

        [Header("Objetivos")]
        [SerializeField] private QuestData findWater;
        [SerializeField] private QuestData fillAndRest;
        [SerializeField] private QuestData followSak;

        private DialogueData lastFinished;

        private void OnEnable()
        {
            channels.checkpointReached.Register(OnCheckpoint);
            channels.dialogueFinished.Register(OnDialogueFinished);
        }

        private void OnDisable()
        {
            channels.checkpointReached.Unregister(OnCheckpoint);
            channels.dialogueFinished.Unregister(OnDialogueFinished);
        }

        private void Start() => StartCoroutine(Intro());

        // Viñetas 04–05: despierta tendido junto al cenote, sin HUD; luego aparece el HUD y el objetivo.
        private IEnumerator Intro()
        {
            channels.hudVisible?.Raise(false);
            GameplayLock.Push();
            playerVisual.localRotation = Quaternion.Euler(0f, 0f, 90f);

            if (SceneLoader.SceneHandlesFadeIn)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                yield return SceneLoader.Fader.FadeTo(0f, 2.2f);
                SceneLoader.ConsumeSceneFadeIn();
            }
            yield return new WaitForSeconds(1.2f);

            // Se incorpora.
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                playerVisual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f, 0f, t / 0.4f));
                yield return null;
            }
            playerVisual.localRotation = Quaternion.identity;
            GameplayLock.Pop();

            yield return SayAndWait(wakeUp);

            channels.hudVisible?.Raise(true);
            channels.Toast("Zona 1 · Selva y cenote");
            channels.quests.Begin(findWater);
            channels.tutorial?.Raise("Usa  <b>W A S D</b>  para moverte  ·  <b>Shift</b> para correr");

            while (!player.IsMoving) yield return null;
            yield return new WaitForSeconds(1.2f);
            channels.tutorial?.Raise(string.Empty);
            yield return SayAndWait(thirsty);
            channels.tutorial?.Raise("<b>E</b> para interactuar  ·  <b>Tab</b> inventario  ·  <b>Esc</b> pausa");
            yield return new WaitForSeconds(5f);
            channels.tutorial?.Raise("<b>Clic izq.</b> golpe  ·  <b>Clic der.</b> lanzar piedra  ·  <b>Ctrl</b> agacharse y esconderse");
            yield return new WaitForSeconds(5f);
            channels.tutorial?.Raise(string.Empty);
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
            if (d == sakToVillage) StartFollowing();
        }

        // Viñeta 11: tras conocer la jícara, descansar en la fogata guarda la partida y Sak propone ir a la aldea.
        private void OnCheckpoint(Vector2 _)
        {
            if (!channels.quests.IsActive(fillAndRest)) return;
            channels.quests.Complete(fillAndRest);
            channels.Say(sakToVillage);
        }

        // Viñeta 12: Sak Nikte' guía a Emiliano por el sacbé hasta la salida.
        private void StartFollowing()
        {
            channels.quests.Begin(followSak);
            exit.Unlock();
            sak.SetDialogues(sakOnTheWay, sakOnTheWay);
            sakWalker.Walk();
        }
    }
}
