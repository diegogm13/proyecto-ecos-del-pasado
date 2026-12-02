using Ecos.Data;
using Ecos.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ecos.Player
{
    /// <summary>
    /// Luz de la antorcha de ocote (GDD §8: "ilumina cuevas"). Se enciende al equiparla, o sola cuando
    /// Emiliano entra a un lugar oscuro llevando la antorcha. La llama parpadea un poco.
    /// </summary>
    public class PlayerTorchLight : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private ItemDefinition torch;
        [SerializeField] private Light2D torchLight;
        [SerializeField] private float baseIntensity = 1.1f;

        private static bool darkHintShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => darkHintShown = false;

        private void Update()
        {
            if (torchLight == null) return;

            bool equipped = channels.inventory.Equipped == torch;
            bool carriedInDark = DarkZone.PlayerInside && channels.inventory.Has(torch);
            bool on = equipped || carriedInDark;
            torchLight.enabled = on;
            if (on) torchLight.intensity = baseIntensity * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, 0f));

            if (DarkZone.PlayerInside && !channels.inventory.Has(torch) && !darkHintShown)
            {
                darkHintShown = true;
                channels.Toast("Está muy oscuro. Una antorcha ayudaría a ver.");
            }
        }
    }
}
