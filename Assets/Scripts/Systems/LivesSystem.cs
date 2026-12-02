using System.Collections;
using Ecos.Data;
using Ecos.Player;
using UnityEngine;

namespace Ecos.Systems
{
    /// <summary>
    /// Intentos del jugador (requisito SA). Al morir pierde un intento y reaparece en el último
    /// punto de guardado con el inventario intacto (GDD §3); sin intentos se dispara Game Over.
    /// Escucha canales de evento: no conoce a las fogatas ni al HUD.
    /// </summary>
    public class LivesSystem : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private float respawnDelay = 1.6f;
        [SerializeField] private float minSurvivalOnRespawn = 50f;

        private Vector2 respawnPoint;

        private void Awake() => respawnPoint = player.transform.position;

        private void OnEnable()
        {
            channels.playerDied.Register(OnPlayerDied);
            channels.checkpointReached.Register(OnCheckpoint);
        }

        private void OnDisable()
        {
            channels.playerDied.Unregister(OnPlayerDied);
            channels.checkpointReached.Unregister(OnCheckpoint);
        }

        private void OnCheckpoint(Vector2 position) => respawnPoint = position;

        private void OnPlayerDied() => StartCoroutine(HandleDeath());

        private IEnumerator HandleDeath()
        {
            channels.lives.Add(-1);
            yield return new WaitForSeconds(respawnDelay);

            if (channels.lives.Value <= 0)
            {
                channels.gameOver?.Raise();
                yield break;
            }

            movement.Teleport(respawnPoint);
            // Evita reaparecer muriendo de hambre o sed de inmediato.
            if (channels.hunger.Value < minSurvivalOnRespawn) channels.hunger.Value = minSurvivalOnRespawn;
            if (channels.thirst.Value < minSurvivalOnRespawn) channels.thirst.Value = minSurvivalOnRespawn;
            player.Revive();
            channels.Toast($"Intentos restantes: {channels.lives.Value}");
        }
    }
}
