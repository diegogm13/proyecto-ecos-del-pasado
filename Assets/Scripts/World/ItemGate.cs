using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Paso bloqueado que se abre cuando el inventario tiene un objeto (la cueva con la antorcha,
    /// el cenote profundo con la cuerda). Sin el objeto, avisa qué falta. Una vez abierta, queda abierta.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ItemGate : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField] private Collider2D blocker;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private string lockedMessage = "Está bloqueado.";

        private bool open;
        private float nextMessage;

        private void OnEnable() => channels.inventory.OnChanged += Refresh;

        private void OnDisable() => channels.inventory.OnChanged -= Refresh;

        private void Start() => Refresh();

        private void Refresh()
        {
            if (open || !channels.inventory.Has(requiredItem)) return;

            open = true;
            if (blocker != null) blocker.enabled = false;
            if (visual != null) visual.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (open || !other.CompareTag("Player")) return;
            if (Time.time < nextMessage) return;
            nextMessage = Time.time + 3f;
            channels.Toast(lockedMessage);
        }
    }
}
