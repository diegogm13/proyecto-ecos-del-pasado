using UnityEngine;

namespace Ecos.Data
{
    /// <summary>Objetivo del jugador (GDD §4: máximo tres activos).</summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Quest", fileName = "QS_NuevoObjetivo")]
    public class QuestData : ScriptableObject
    {
        public string id;
        [TextArea] public string description;
        public int scoreOnComplete = 150;
        [Tooltip("Id del ObjectiveTarget de la escena al que apunta el marcador (vacío = sin marcador).")]
        public string targetId;
    }
}
