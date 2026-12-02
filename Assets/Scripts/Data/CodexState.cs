using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Data
{
    /// <summary>
    /// Conocimiento adquirido (pilar "Aprender para sobrevivir"). Un objeto con ficha del Códice
    /// solo se puede usar cuando su entrada está registrada aquí.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/State/Codex", fileName = "ST_Codice")]
    public class CodexState : ScriptableObject
    {
        [Tooltip("Todas las entradas del juego, para mostrar el progreso (p. ej. 1/10).")]
        public List<CodexEntry> allEntries = new();

        [NonSerialized] private readonly List<CodexEntry> discovered = new();

        /// <summary>Se dispara al registrar una entrada nueva (UI del Códice, sonido, puntaje).</summary>
        public event Action<CodexEntry> OnDiscovered;

        public IReadOnlyList<CodexEntry> Discovered => discovered;
        public int Total => allEntries.Count;

        public bool IsKnown(CodexEntry entry) => entry == null || discovered.Contains(entry);

        public bool IsKnown(ItemDefinition item) => item == null || IsKnown(item.codexEntry);

        public bool Identify(CodexEntry entry)
        {
            if (entry == null || discovered.Contains(entry)) return false;
            discovered.Add(entry);
            OnDiscovered?.Invoke(entry);
            return true;
        }

        public void ResetState() => discovered.Clear();

        private void OnEnable() => discovered.Clear();
    }
}
