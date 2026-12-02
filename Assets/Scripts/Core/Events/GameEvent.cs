using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Canal de evento sin parámetros guardado como asset. Los emisores llaman Raise()
    /// y los oyentes se suscriben sin conocerse entre sí ni depender de objetos de la escena.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Events/Game Event", fileName = "GE_NuevoEvento")]
    public class GameEvent : ScriptableObject
    {
        [TextArea] [SerializeField] private string description;

        [NonSerialized] private List<Action> listenerList;
        private List<Action> listeners => listenerList ??= new List<Action>();

        public void Raise()
        {
            // Recorrido inverso: un oyente puede desuscribirse durante el aviso.
            for (int i = listeners.Count - 1; i >= 0; i--)
                listeners[i]?.Invoke();
        }

        public void Register(Action listener)
        {
            if (!listeners.Contains(listener)) listeners.Add(listener);
        }

        public void Unregister(Action listener) => listeners.Remove(listener);
    }
}
