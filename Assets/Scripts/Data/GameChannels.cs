using Ecos.Core;
using UnityEngine;

namespace Ecos.Data
{
    /// <summary>
    /// Agrupa los canales y variables compartidos de la partida en un solo asset, para asignar
    /// una referencia en lugar de diez. Los sistemas siguen sin conocerse entre sí.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/State/Game Channels", fileName = "GC_Canales")]
    public class GameChannels : ScriptableObject
    {
        [Header("Estado del jugador")]
        public FloatVariable health;
        public FloatVariable hunger;
        public FloatVariable thirst;

        [Header("Progreso")]
        public IntVariable score;
        public IntVariable lives;
        public IntVariable jadeFragments;
        public InventoryState inventory;
        public CodexState codex;
        public QuestState quests;

        [Header("Eventos")]
        public GameEvent playerDamaged;
        public GameEvent playerDied;
        public GameEvent gameOver;
        public Vector2Event checkpointReached;
        public Vector2Event noiseMade;

        public DialogueEvent dialogueRequested;
        public DialogueEvent dialogueFinished;

        [Header("Mensajes de UI")]
        public StringEvent toast;
        public StringEvent objective;
        public StringEvent interactPrompt;
        public StringEvent tutorial;
        public BoolEvent hudVisible;
        public BoolEvent nightChanged;     // true = empieza la noche, false = amanece

        public void Say(DialogueData dialogue)
        {
            if (dialogue != null && dialogueRequested != null) dialogueRequested.Raise(dialogue);
        }

        public void Toast(string message)
        {
            if (toast != null) toast.Raise(message);
        }

        public void AddScore(int points, string reason = null)
        {
            if (score == null || points == 0) return;
            score.Add(points);
            if (!string.IsNullOrEmpty(reason)) Toast($"+{points}  {reason}");
        }

        /// <summary>Restablece todo el estado para una partida nueva.</summary>
        public void ResetRun(CharacterStats stats, SurvivalConfig survival)
        {
            health?.SetInitial(stats != null ? stats.maxHealth : 100f);
            hunger?.SetInitial(survival != null ? survival.startHunger : 100f);
            thirst?.SetInitial(survival != null ? survival.startThirst : 100f);
            score?.ResetValue();
            if (lives != null) lives.Value = stats != null ? stats.startingLives : 3;
            jadeFragments?.ResetValue();
            inventory?.ResetState();
            codex?.ResetState();
            quests?.ResetState();
        }
    }
}
