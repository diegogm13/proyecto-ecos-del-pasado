using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Área de hierba alta. Lleva la cuenta de si el jugador está dentro: la serpiente solo asoma
    /// cuando Emiliano entra en el pastizal, no por cercanía (GDD §6, viñeta 08).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class GrassZone : MonoBehaviour
    {
        public bool PlayerInside { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) PlayerInside = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) PlayerInside = false;
        }
    }
}
