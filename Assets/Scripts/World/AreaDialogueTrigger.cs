using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Lanza un diálogo o pensamiento la primera vez que el jugador entra en un área
    /// (la placa de la vitrina, "Algo se mueve ahí… mejor lo rodeo").
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class AreaDialogueTrigger : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private bool once = true;

        private bool done;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if ((once && done) || !other.CompareTag("Player")) return;
            done = true;
            channels.Say(dialogue);
        }
    }
}
