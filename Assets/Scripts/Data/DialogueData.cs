using System;
using UnityEngine;

namespace Ecos.Data
{
    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        [TextArea(2, 4)] public string text;
        [Tooltip("Pensamiento interno: se muestra en cursiva y con '(pensando)'.")]
        public bool thought;
    }

    /// <summary>
    /// Conversación (Guion técnico). Al terminar puede identificar un objeto del Códice,
    /// entregar un objeto o completar/activar objetivos, sin que el NPC conozca esos sistemas.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Dialogue", fileName = "DL_NuevoDialogo")]
    public class DialogueData : ScriptableObject
    {
        public DialogueLine[] lines;

        [Header("Efectos al terminar")]
        public CodexEntry identifies;
        public ItemDefinition givesItem;
        public int givesAmount = 1;
        public QuestData completesQuest;
        public QuestData startsQuest;
    }
}
