using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Data
{
    /// <summary>
    /// Objetivos de la partida (GDD §4: máximo tres activos). Muestra el más reciente en el HUD
    /// y otorga puntaje al completarse.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/State/Quests", fileName = "ST_Objetivos")]
    public class QuestState : ScriptableObject
    {
        public const int MaxActive = 3;

        [SerializeField] private GameChannels channels;

        [NonSerialized] private readonly List<QuestData> active = new();
        [NonSerialized] private readonly List<QuestData> completed = new();

        public event Action<QuestData> OnCompleted;
        public event Action OnChanged;

        public IReadOnlyList<QuestData> Active => active;

        public bool IsActive(QuestData q) => q != null && active.Contains(q);
        public bool IsCompleted(QuestData q) => q != null && completed.Contains(q);

        public void Begin(QuestData quest)
        {
            if (quest == null || active.Contains(quest) || completed.Contains(quest)) return;
            active.Add(quest);
            if (active.Count > MaxActive) active.RemoveAt(0);
            Refresh();
        }

        public bool Complete(QuestData quest)
        {
            if (quest == null || completed.Contains(quest)) return false;
            active.Remove(quest);
            completed.Add(quest);
            if (channels != null) channels.AddScore(quest.scoreOnComplete, "Objetivo cumplido");
            OnCompleted?.Invoke(quest);
            Refresh();
            return true;
        }

        public void ResetState()
        {
            active.Clear();
            completed.Clear();
            Refresh();
        }

        private void Refresh()
        {
            if (channels != null && channels.objective != null)
                channels.objective.Raise(active.Count > 0 ? active[^1].description : string.Empty);
            OnChanged?.Invoke();
        }

        private void OnEnable()
        {
            active.Clear();
            completed.Clear();
        }
    }
}
