using Ecos.Core;
using Ecos.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ecos.Systems
{
    /// <summary>
    /// Retroalimentación visual con post-processing: al recibir daño, la viñeta se pone roja y se cierra
    /// un instante, y luego vuelve a su estado normal. Escucha el canal playerDamaged (ScriptableObject).
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class PostFXFeedback : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private Color hurtColor = new(0.75f, 0.05f, 0.05f);
        [SerializeField] private float hurtIntensity = 0.5f;
        [SerializeField] private float recoverSeconds = 0.6f;

        private Vignette vignette;
        private Color baseColor;
        private float baseIntensity;
        private float hurt;   // 1 = recién golpeado, 0 = normal

        private void Awake()
        {
            // volume.profile crea una copia en tiempo de ejecución: el asset del perfil no se modifica.
            if (GetComponent<Volume>().profile.TryGet(out vignette))
            {
                baseColor = vignette.color.value;
                baseIntensity = vignette.intensity.value;
            }
        }

        private void OnEnable() { if (channels != null && channels.playerDamaged != null) channels.playerDamaged.Register(OnDamaged); }

        private void OnDisable() { if (channels != null && channels.playerDamaged != null) channels.playerDamaged.Unregister(OnDamaged); }

        private void OnDamaged() => hurt = 1f;

        private void Update()
        {
            if (vignette == null || hurt <= 0f) return;
            hurt = Mathf.Max(0f, hurt - Time.unscaledDeltaTime / recoverSeconds);
            vignette.color.Override(Color.Lerp(baseColor, hurtColor, hurt));
            vignette.intensity.Override(Mathf.Lerp(baseIntensity, hurtIntensity, hurt));
        }
    }
}
