using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.Systems;
using Ecos.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ecos.World
{
    /// <summary>
    /// Viñetas 02–03: al pulsar E sobre la vitrina se bloquea el control, el glifo se ilumina en cian,
    /// crecen los anillos del viaje en el tiempo y la pantalla se funde a blanco y luego a negro
    /// mientras se carga Zona1_Selva.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MuseumVitrina : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite litSprite;
        [SerializeField] private Light2D glow;
        [SerializeField] private TimeTravelEffect effect;
        [SerializeField] private CameraShakerTrigger shake;
        [SerializeField] private QuestData completesQuest;

        private bool used;

        public string Prompt => "Tocar el fragmento de jade";

        public bool CanInteract(GameObject player) => !used;

        public void Interact(GameObject player)
        {
            if (used) return;
            used = true;
            if (completesQuest != null) channels.quests.Complete(completesQuest);
            StartCoroutine(Sequence());
        }

        private IEnumerator Sequence()
        {
            GameplayLock.Push();
            spriteRenderer.sprite = litSprite;

            // El glifo se enciende en cian mientras crece un zumbido (3 s, guion técnico viñeta 02).
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                if (glow != null)
                {
                    glow.intensity = Mathf.Lerp(0f, 4f, t / 3f) * (1f + Mathf.Sin(t * 18f) * 0.15f);
                    glow.pointLightOuterRadius = Mathf.Lerp(1f, 6f, t / 3f);
                }
                if (shake != null && t > 1.5f) shake.Pulse(0.15f);
                yield return null;
            }

            if (effect != null) yield return effect.Play();

            // Fundido a blanco y luego a negro; la Zona 1 se encarga de aparecer desde negro (despertar).
            SceneLoader.Load(SceneLoader.Zone1, Color.white, Color.black, 0.4f, 1.2f, 0f, null, sceneHandlesFadeIn: true);
        }
    }
}
