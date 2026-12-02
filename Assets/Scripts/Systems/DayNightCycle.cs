using Ecos.Core;
using Ecos.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ecos.Systems
{
    /// <summary>
    /// Ciclo día/noche de la Zona 2 (GDD §7: 6 minutos de día y 3 de noche). Atenúa la luz global
    /// y avisa por canal cuando empieza y termina la noche; los jaguares escuchan ese canal.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private Light2D globalLight;
        [SerializeField] private float daySeconds = 360f;
        [SerializeField] private float nightSeconds = 180f;
        [SerializeField] private float transitionSeconds = 10f;
        [SerializeField] private float dayIntensity = 1f;
        [SerializeField] private float nightIntensity = 0.4f;
        [SerializeField] private Color dayColor = new(1f, 0.95f, 0.85f);
        [SerializeField] private Color nightColor = new(0.45f, 0.5f, 0.9f);

        private bool isNight;
        private float timer;
        private float blend;

        public bool IsNight => isNight;

        private void Start()
        {
            channels.nightChanged?.Raise(false);   // empieza de día
            ApplyLight();
        }

        private void Update()
        {
            timer += Time.deltaTime;
            float limit = isNight ? nightSeconds : daySeconds;
            if (timer >= limit)
            {
                timer = 0f;
                isNight = !isNight;
                channels.nightChanged?.Raise(isNight);
                channels.Toast(isNight ? "Cae la noche… se oyen rugidos en la selva." : "Amanece en la aldea.");
            }

            blend = Mathf.MoveTowards(blend, isNight ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, transitionSeconds));
            ApplyLight();
        }

        private void ApplyLight()
        {
            if (globalLight == null) return;
            globalLight.intensity = Mathf.Lerp(dayIntensity, nightIntensity, blend);
            globalLight.color = Color.Lerp(dayColor, nightColor, blend);
        }
    }
}
