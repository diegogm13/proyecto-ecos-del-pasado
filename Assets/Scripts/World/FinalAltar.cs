using System;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Altar del cenote sagrado (GDD Acto 4): con los tres fragmentos de jade, E los une y activa el regreso.
    /// Solo se puede usar después de hablar con Aj K'in Balam (lo habilita la historia de la Zona 4).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FinalAltar : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private ItemDefinition jade;
        [SerializeField] private int fragmentsNeeded = 3;

        public event Action Activated;
        public bool Ready { get; set; }
        private bool used;

        public string Prompt => Ready ? "Unir los fragmentos de jade" : "Altar del cenote sagrado";

        public bool CanInteract(GameObject player) => !used;

        public void Interact(GameObject player)
        {
            if (!Ready)
            {
                channels.Toast("Primero habla con Aj K'in Balam, junto al cenote.");
                return;
            }
            int count = channels.inventory.Count(jade);
            if (count < fragmentsNeeded)
            {
                channels.Toast($"Faltan fragmentos de jade ({count}/{fragmentsNeeded}).");
                return;
            }
            used = true;
            Activated?.Invoke();
        }
    }
}
