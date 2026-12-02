using Cinemachine;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>Sacudida de cámara bajo demanda (cinemáticas, golpes). Limita la frecuencia de impulsos.</summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraShakerTrigger : MonoBehaviour
    {
        [SerializeField] private float minInterval = 0.08f;

        private CinemachineImpulseSource source;
        private float next;

        private void Awake() => source = GetComponent<CinemachineImpulseSource>();

        public void Pulse(float force)
        {
            if (Time.time < next) return;
            next = Time.time + minInterval;
            source.GenerateImpulse(force);
        }
    }
}
