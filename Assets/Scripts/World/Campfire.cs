using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Fogata o altar: punto de guardado (GDD §4). Avisa por canal de evento la posición de
    /// reaparición; LivesSystem la escucha sin que la fogata lo conozca.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Campfire : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private Vector2 respawnOffset = new(0f, -1f);
        [SerializeField] private int scoreFirstTime = 50;
        [SerializeField] private ParticleSystem activationFx;

        // Fogatas en escena: el jaguar huye de la luz (GDD §6, Zona 2).
        private static readonly System.Collections.Generic.List<Campfire> all = new();

        private bool activated;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public static bool AnyWithin(Vector2 position, float radius)
        {
            foreach (Campfire fire in all)
            {
                if (((Vector2)fire.transform.position - position).sqrMagnitude <= radius * radius) return true;
            }
            return false;
        }

        public static Vector2 NearestPosition(Vector2 position)
        {
            Vector2 best = position;
            float bestDistance = float.MaxValue;
            foreach (Campfire fire in all)
            {
                float d = ((Vector2)fire.transform.position - position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = fire.transform.position; }
            }
            return best;
        }

        [Header("Textos (fogata o altar)")]
        [SerializeField] private string promptFirst = "Encender fogata (guardar)";
        [SerializeField] private string promptRest = "Descansar";

        public string Prompt => activated ? promptRest : promptFirst;

        public bool CanInteract(GameObject player) => true;

        public void Interact(GameObject player)
        {
            channels.checkpointReached?.Raise((Vector2)transform.position + respawnOffset);
            if (activationFx != null) activationFx.Play();

            if (!activated)
            {
                activated = true;
                channels.AddScore(scoreFirstTime);
            }
            channels.Toast("Partida guardada");
        }
    }
}
