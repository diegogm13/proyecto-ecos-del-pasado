using Ecos.Data;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Reglas del GDD §4: el hambre baja 1 punto cada 6 s y la sed 1 cada 4 s (el doble al correr);
    /// con alguna en 0 la vida baja 1/s; con ambas sobre 50 la vida se recupera 1 cada 3 s.
    /// </summary>
    public class SurvivalSystem : MonoBehaviour
    {
        [SerializeField] private SurvivalConfig config;
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private PlayerHealth health;

        private bool warnedThirst, warnedHunger;

        private void Update()
        {
            if (health == null || health.IsDead) return;
            float dt = Time.deltaTime;

            float thirstRate = 1f / config.thirstSecondsPerPoint;
            if (movement != null && movement.IsRunning) thirstRate *= config.runThirstMultiplier;
            channels.thirst.Add(-thirstRate * dt);
            channels.hunger.Add(-dt / config.hungerSecondsPerPoint);

            bool starving = channels.hunger.Value <= 0f || channels.thirst.Value <= 0f;
            if (starving)
            {
                health.Drain(config.starvationDamagePerSecond * dt);
            }
            else if (channels.hunger.Value > config.regenThreshold && channels.thirst.Value > config.regenThreshold)
            {
                health.Heal(dt / config.regenSecondsPerPoint);
            }

            Warn(ref warnedThirst, channels.thirst.Value, "Tengo mucha sed… necesito agua.");
            Warn(ref warnedHunger, channels.hunger.Value, "Tengo hambre… debería comer algo.");
        }

        private void Warn(ref bool warned, float value, string message)
        {
            if (!warned && value <= 20f)
            {
                warned = true;
                channels.Toast(message);
            }
            else if (value > 35f)
            {
                warned = false;
            }
        }
    }
}
