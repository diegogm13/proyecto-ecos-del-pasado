using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Todo lo que puede recibir daño (jugador, enemigos).</summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(float amount, Vector2 sourcePosition);
    }

    /// <summary>Todo lo que reacciona a la tecla E (objetos, agua, fogatas, personajes).</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(GameObject player);
        void Interact(GameObject player);
        Transform transform { get; }
    }

    /// <summary>
    /// Bloqueo del control del jugador (diálogos, pausa, cinemáticas, muerte).
    /// Usa un contador para que varios sistemas puedan bloquear a la vez sin pisarse.
    /// </summary>
    public static class GameplayLock
    {
        private static int locks;
        private static int unlockedFrame = -1;

        /// <summary>Bloqueado, o liberado en este mismo cuadro (la E que cierra un diálogo no debe reabrirlo).</summary>
        public static bool IsLocked => locks > 0 || Time.frameCount == unlockedFrame;

        public static void Push() => locks++;

        public static void Pop()
        {
            if (locks == 0) return;
            locks--;
            if (locks == 0) unlockedFrame = Time.frameCount;
        }

        public static void Clear() => locks = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            locks = 0;
            unlockedFrame = -1;
        }
    }
}
