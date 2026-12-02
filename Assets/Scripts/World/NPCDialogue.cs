using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Personaje con quien se puede hablar (E). La primera vez usa la conversación principal y
    /// después una línea de recordatorio. La historia de la zona puede cambiar la conversación.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        private static readonly int FaceX = Animator.StringToHash("FaceX");
        private static readonly int FaceY = Animator.StringToHash("FaceY");

        [SerializeField] private GameChannels channels;
        [SerializeField] private string displayName = "Sak Nikte'";
        [SerializeField] private DialogueData firstDialogue;
        [SerializeField] private DialogueData repeatDialogue;
        [SerializeField] private Animator animator;

        [Header("Si al jugador le falta un objeto")]
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField] private DialogueData missingItemDialogue;

        private bool talked;

        public bool Talked => talked;
        public bool Interactable { get; set; } = true;

        public string Prompt => $"Hablar con {displayName}";

        public bool CanInteract(GameObject player) => Interactable;

        public void Interact(GameObject player)
        {
            FaceTowards(player.transform.position);
            if (!talked && requiredItem != null && missingItemDialogue != null && !channels.inventory.Has(requiredItem))
            {
                channels.Say(missingItemDialogue);   // no cuenta como la conversación principal
                return;
            }
            DialogueData d = !talked || repeatDialogue == null ? firstDialogue : repeatDialogue;
            talked = true;
            channels.Say(d);
        }

        public void SetDialogues(DialogueData first, DialogueData repeat)
        {
            firstDialogue = first;
            repeatDialogue = repeat;
            requiredItem = null;
            talked = false;
        }

        public void FaceTowards(Vector3 target)
        {
            if (animator == null) return;
            Vector2 d = target - transform.position;
            Vector2 face = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
            animator.SetFloat(FaceX, face.x);
            animator.SetFloat(FaceY, face.y);
        }
    }
}
