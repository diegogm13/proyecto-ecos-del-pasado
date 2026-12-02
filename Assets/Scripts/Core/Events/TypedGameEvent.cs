using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Canal de evento con un parámetro. Las clases concretas existen porque Unity no serializa genéricos.</summary>
    public abstract class TypedGameEvent<T> : ScriptableObject
    {
        [TextArea] [SerializeField] private string description;

        // Inicialización perezosa: robusta aunque Unity deserialice el asset sin ejecutar el constructor.
        [NonSerialized] private List<Action<T>> listenerList;
        private List<Action<T>> listeners => listenerList ??= new List<Action<T>>();

        public void Raise(T value)
        {
            for (int i = listeners.Count - 1; i >= 0; i--)
                listeners[i]?.Invoke(value);
        }

        public void Register(Action<T> listener)
        {
            if (!listeners.Contains(listener)) listeners.Add(listener);
        }

        public void Unregister(Action<T> listener) => listeners.Remove(listener);
    }
}
