using UnityEngine;
using UnityEngine.Events;

namespace Ecos.Core
{
    /// <summary>
    /// Conecta un GameEvent con respuestas configurables desde el Inspector
    /// (sonidos, partículas, activar objetos) sin escribir código nuevo.
    /// </summary>
    public class GameEventListener : MonoBehaviour
    {
        [SerializeField] private GameEvent gameEvent;
        [SerializeField] private UnityEvent response;

        private void OnEnable()
        {
            if (gameEvent != null) gameEvent.Register(OnRaised);
        }

        private void OnDisable()
        {
            if (gameEvent != null) gameEvent.Unregister(OnRaised);
        }

        private void OnRaised() => response?.Invoke();
    }
}
