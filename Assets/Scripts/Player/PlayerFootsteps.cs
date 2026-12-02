using Ecos.Core;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Pasos de Emiliano: suenan al ritmo del movimiento; más rápido al correr y más suave al ir
    /// agachado (GDD §4: agachado hace menos ruido). Alterna varios sonidos con un poco de variación de tono.
    /// </summary>
    public class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private float walkInterval = 0.38f;
        [SerializeField] private float runInterval = 0.26f;
        [SerializeField] private float crouchInterval = 0.55f;
        [SerializeField] private float walkVolume = 0.5f;
        [SerializeField] private float runVolume = 0.7f;
        [SerializeField] private float crouchVolume = 0.2f;

        private float timer;
        private int last = -1;

        private void Update()
        {
            if (movement == null || source == null || steps == null || steps.Length == 0) return;
            if (!movement.IsMoving || GameplayLock.IsLocked) { timer = 0f; return; }

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            bool running = movement.IsRunning, crouching = movement.IsCrouching;
            timer = running ? runInterval : crouching ? crouchInterval : walkInterval;

            int index = Random.Range(0, steps.Length);
            if (index == last && steps.Length > 1) index = (index + 1) % steps.Length;   // no repite el mismo paso
            last = index;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(steps[index], running ? runVolume : crouching ? crouchVolume : walkVolume);
        }
    }
}
