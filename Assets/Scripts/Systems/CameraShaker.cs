using Cinemachine;
using Ecos.Core;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Game feel (criterio DE): genera un Impulse de Cinemachine cuando se dispara un canal
    /// de evento (daño recibido, golpe acertado). La cámara virtual tiene un ImpulseListener.
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraShaker : MonoBehaviour
    {
        [SerializeField] private GameEvent trigger;
        [SerializeField] private float force = 1f;

        private CinemachineImpulseSource source;

        private void Awake() => source = GetComponent<CinemachineImpulseSource>();

        private void OnEnable() { if (trigger != null) trigger.Register(Shake); }
        private void OnDisable() { if (trigger != null) trigger.Unregister(Shake); }

        public void Shake() => source.GenerateImpulse(force);
    }
}
