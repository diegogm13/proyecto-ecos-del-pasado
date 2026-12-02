using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Busca el interactuable más cercano, muestra el ícono "E" sobre él (GDD §4) y lo activa
    /// al pulsar E. Revisa cada 0.1 s en lugar de cada frame (optimización).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private GameChannels channels;
        [SerializeField] private float radius = 1.1f;
        [SerializeField] private Vector2 offset = new(0f, 0.4f);
        [SerializeField] private LayerMask interactableMask = ~0;
        [SerializeField] private Transform promptIcon;

        private readonly Collider2D[] hits = new Collider2D[12];
        private IInteractable current;
        private float nextScan;
        private string lastPrompt;

        private void OnEnable() => input.InteractPressed += Interact;
        private void OnDisable() => input.InteractPressed -= Interact;

        private void Update()
        {
            // Tiempo sin escalar: con la pausa o el inventario abiertos (timeScale = 0) el aviso debe ocultarse.
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.1f;
                current = GameplayLock.IsLocked ? null : FindNearest();
            }

            bool visible = current != null && current as Object != null;
            if (promptIcon != null)
            {
                promptIcon.gameObject.SetActive(visible);
                if (visible) promptIcon.position = current.transform.position + Vector3.up * 1.2f;
            }

            string prompt = visible ? current.Prompt : string.Empty;
            if (prompt != lastPrompt)
            {
                lastPrompt = prompt;
                channels.interactPrompt?.Raise(prompt);
            }
        }

        private IInteractable FindNearest()
        {
            Vector2 origin = (Vector2)transform.position + offset;
            ContactFilter2D filter = new() { useTriggers = true, useLayerMask = true, layerMask = interactableMask };
            int count = Physics2D.OverlapCircle(origin, radius, filter, hits);

            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].TryGetComponent(out IInteractable candidate)) continue;
                if (!candidate.CanInteract(gameObject)) continue;
                float dist = ((Vector2)hits[i].transform.position - origin).sqrMagnitude;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = candidate;
                }
            }
            return best;
        }

        private void Interact()
        {
            if (current == null || current as Object == null) return;
            current.Interact(gameObject);
            nextScan = 0f; // reevaluar de inmediato (el objeto pudo desaparecer)
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere((Vector2)transform.position + offset, radius);
        }
    }
}
