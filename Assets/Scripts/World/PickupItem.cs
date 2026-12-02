using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Objeto recogible. Si su ficha del Códice no se conoce aparece como "???" (GDD §4).
    /// Puede reaparecer (frutos de un arbusto) o desaparecer al recogerse.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PickupItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private ItemDefinition item;
        [SerializeField] private int amount = 1;
        [Tooltip("Usos con los que se recoge (-1 = los del objeto). La jícara se recoge vacía: 0.")]
        [SerializeField] private int startCharges = -1;
        [Tooltip("Segundos para volver a estar disponible; 0 = se destruye al recogerlo.")]
        [SerializeField] private float respawnSeconds;
        [Tooltip("Sprite que cambia al agotarse (p. ej. arbusto sin frutos). Vacío = se oculta.")]
        [SerializeField] private SpriteRenderer pickupVisual;
        [SerializeField] private Sprite depletedSprite;

        [Header("Herramienta necesaria (p. ej. la coa para excavar camotes)")]
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField] private string requiredMessage;
        [SerializeField] private string verb = "Recoger";

        [Tooltip("Objetivo que se cumple al recoger este objeto (p. ej. el fragmento de la cueva).")]
        [SerializeField] private QuestData completesQuest;

        private float availableAt;
        private Sprite originalSprite;

        private void Awake()
        {
            if (pickupVisual != null) originalSprite = pickupVisual.sprite;
        }

        public ItemDefinition Item => item;

        public string Prompt => $"{verb} {DisplayName}";

        private string DisplayName => channels.codex.IsKnown(item) ? item.displayName : "???";

        public bool CanInteract(GameObject player) => Time.time >= availableAt;

        public void Interact(GameObject player)
        {
            if (requiredItem != null && !channels.inventory.Has(requiredItem))
            {
                channels.Toast(requiredMessage);
                return;
            }

            int added = channels.inventory.Add(item, amount, startCharges);
            if (added == 0)
            {
                channels.Toast("El inventario está lleno");
                return;
            }

            channels.Toast($"Obtuviste: {DisplayName}{(added > 1 ? $" x{added}" : "")}");
            channels.AddScore(item.scoreOnPickup);
            if (completesQuest != null) channels.quests.Complete(completesQuest);

            if (respawnSeconds <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            availableAt = Time.time + respawnSeconds;
            if (pickupVisual != null)
            {
                if (depletedSprite != null) pickupVisual.sprite = depletedSprite;
                else pickupVisual.enabled = false;
            }
            Invoke(nameof(Restore), respawnSeconds);
        }

        private void Restore()
        {
            if (pickupVisual == null) return;
            pickupVisual.enabled = true;
            pickupVisual.sprite = originalSprite;
        }
    }
}
