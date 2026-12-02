using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>Orilla del cenote: beber da +40 de sed y, si la jícara ya es conocida, la rellena (GDD §10).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class WaterSource : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private float thirstRestored = 40f;
        [SerializeField] private ItemDefinition jicara;

        public string Prompt => "Beber agua";

        public bool CanInteract(GameObject player) => true;

        public void Interact(GameObject player)
        {
            channels.thirst.Add(thirstRestored);
            string msg = $"Bebiste agua del cenote (+{thirstRestored:0} sed)";

            if (jicara != null && channels.codex.IsKnown(jicara))
            {
                ItemStack stack = channels.inventory.Find(jicara);
                if (stack != null && stack.charges < jicara.charges)
                {
                    stack.charges = jicara.charges;
                    channels.inventory.NotifyChanged();
                    msg += " · Jícara llena";
                }
            }
            channels.Toast(msg);
        }
    }
}
