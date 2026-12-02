using Ecos.Data;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Sonido de fondo de las zonas (GDD §11: aves, insectos, monos y agua). Dos fuentes en loop, día y
    /// noche, que se cruzan suavemente cuando el canal nightChanged avisa que cae la noche (Zona 2).
    /// </summary>
    public class AmbientAudio : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private AudioSource daySource;
        [SerializeField] private AudioSource nightSource;
        [SerializeField] private float volume = 0.35f;
        [SerializeField] private float fadeSeconds = 4f;

        private bool night;

        private void OnEnable() => channels.nightChanged?.Register(OnNightChanged);

        private void OnDisable() => channels.nightChanged?.Unregister(OnNightChanged);

        private void Start()
        {
            if (daySource != null) { daySource.volume = volume; daySource.Play(); }
            if (nightSource != null) { nightSource.volume = 0f; nightSource.Play(); }
        }

        private void OnNightChanged(bool isNight) => night = isNight;

        private void Update()
        {
            float step = volume * Time.unscaledDeltaTime / Mathf.Max(0.1f, fadeSeconds);
            if (daySource != null) daySource.volume = Mathf.MoveTowards(daySource.volume, night ? 0f : volume, step);
            if (nightSource != null) nightSource.volume = Mathf.MoveTowards(nightSource.volume, night ? volume : 0f, step);
        }
    }
}
