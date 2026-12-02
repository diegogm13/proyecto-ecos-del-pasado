using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Escondite (GDD §4): arbustos y milpa alta. Si el jugador está agachado dentro de esta área,
    /// los enemigos no lo ven (lo comprueba PlayerStealth).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HidingSpot : MonoBehaviour { }
}
