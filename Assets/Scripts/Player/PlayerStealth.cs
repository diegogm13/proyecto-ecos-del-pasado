using Ecos.Data;
using Ecos.World;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Sigilo (GDD §4): agachado (Ctrl) hace menos ruido; agachado dentro de un arbusto o la milpa,
    /// queda escondido y los enemigos no lo ven. El sprite se vuelve semitransparente al esconderse.
    /// </summary>
    public class PlayerStealth : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private float hiddenAlpha = 0.5f;

        private static bool hintShown;
        private int spotsInside;
        private bool wasHidden;

        /// <summary>Agachado: los enemigos lo detectan a la mitad de distancia.</summary>
        public bool IsQuiet => movement != null && movement.IsCrouching;

        /// <summary>Agachado dentro de un escondite: los enemigos no lo ven.</summary>
        public bool IsHidden => IsQuiet && spotsInside > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hintShown = false;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<HidingSpot>() != null) spotsInside++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<HidingSpot>() != null) spotsInside = Mathf.Max(0, spotsInside - 1);
        }

        private void Update()
        {
            bool hidden = IsHidden;
            if (hidden == wasHidden) return;
            wasHidden = hidden;

            if (visual != null)
            {
                Color c = visual.color;
                c.a = hidden ? hiddenAlpha : 1f;
                visual.color = c;
            }
            if (hidden && !hintShown)
            {
                hintShown = true;
                channels.Toast("Estás escondido: los animales no te ven mientras sigas agachado.");
            }
        }
    }
}
