using System.Collections.Generic;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Marca un lugar de la escena como destino de un objetivo (QuestData.targetId).
    /// El marcador de objetivo lo encuentra por id sin que el objetivo conozca la escena.
    /// </summary>
    public class ObjectiveTarget : MonoBehaviour
    {
        private static readonly List<ObjectiveTarget> all = new();

        [SerializeField] private string id;
        [SerializeField] private Vector3 markerOffset = new(0f, 1.6f, 0f);

        public string Id => id;
        public Vector3 MarkerPosition => transform.position + markerOffset;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public static ObjectiveTarget Find(string targetId)
        {
            if (string.IsNullOrEmpty(targetId)) return null;
            foreach (ObjectiveTarget t in all)
                if (t.id == targetId) return t;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();
    }
}
