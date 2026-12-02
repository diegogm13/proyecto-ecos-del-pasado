using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Salida de la zona (viñeta 12): con la condición cumplida funde a negro, muestra la tarjeta
    /// de título y carga la siguiente escena; si no, avisa qué falta.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ZoneExit : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private string targetScene = SceneLoader.Zone2;
        [SerializeField] private string titleCard = "Zona 2 · Aldea y milpa";
        [SerializeField] private string lockedMessage = "Todavía no sé a dónde ir… primero debo encontrar agua.";
        [SerializeField] private bool unlocked;

        private float nextMessage;
        private bool used;

        public void Unlock() => unlocked = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used || !other.CompareTag("Player")) return;

            if (!unlocked)
            {
                if (Time.time >= nextMessage)
                {
                    nextMessage = Time.time + 3f;
                    channels.Toast(lockedMessage);
                }
                return;
            }

            used = true;
            GameplayLock.Push();
            if (SceneLoader.Exists(targetScene))
            {
                SceneLoader.Load(targetScene, titleCard);
            }
            else
            {
                // La siguiente zona aún no existe en esta versión: se cierra la demo con la tarjeta de título.
                SceneLoader.Load(SceneLoader.MainMenu, $"{titleCard}\n<size=50%>Continuará en la siguiente versión</size>");
            }
        }
    }
}
