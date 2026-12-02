using System.Collections;
using Cinemachine;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Cuerda del cenote profundo (GDD Zona 3: "la cuerda permite bajar al cenote"). Lleva a un subnivel
    /// aparte (el fondo del cenote) con una transición: Emiliano baja por la cuerda, la pantalla se funde
    /// a negro con un texto y la cámara pasa a los límites del otro espacio, así que no se ve ni se sale
    /// a la plaza. En el borde, la cuerda solo se ve cuando el jugador ya la tiene.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RopeDescent : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private ItemDefinition rope;
        [SerializeField] private Transform landing;                 // dónde aparece el jugador al otro extremo
        [SerializeField] private Collider2D destinationBounds;      // límites de cámara del otro espacio
        [SerializeField] private bool goingDown = true;
        [SerializeField] private string prompt = "Bajar con la cuerda";
        [SerializeField] private string transitionText = "Bajando por la cuerda…";
        [SerializeField] private string arrivalMessage = "Bajaste al fondo del cenote.";
        [SerializeField] private string lockedMessage = "Es muy hondo. Necesitas una cuerda.";
        [SerializeField] private SpriteRenderer ropeVisual;
        [SerializeField] private bool showOnlyWithRope = true;

        private const float ClimbDistance = 0.8f;
        private bool traveling;

        public string Prompt => channels.inventory.Has(rope) ? prompt : "Asomarse al cenote";

        public bool CanInteract(GameObject player) => !traveling;

        private void OnEnable() => channels.inventory.OnChanged += RefreshVisual;

        private void OnDisable() => channels.inventory.OnChanged -= RefreshVisual;

        private void Start() => RefreshVisual();

        private void RefreshVisual()
        {
            if (ropeVisual != null) ropeVisual.enabled = !showOnlyWithRope || channels.inventory.Has(rope);
        }

        public void Interact(GameObject player)
        {
            if (!channels.inventory.Has(rope))
            {
                channels.Toast(lockedMessage);
                return;
            }
            StartCoroutine(Travel(player));
        }

        private IEnumerator Travel(GameObject player)
        {
            traveling = true;
            GameplayLock.Push();
            var body = player.GetComponent<Rigidbody2D>();
            RigidbodyType2D originalType = body != null ? body.bodyType : RigidbodyType2D.Dynamic;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.bodyType = RigidbodyType2D.Kinematic;   // la roca del borde no lo empuja mientras baja
            }
            Vector3 climb = (goingDown ? Vector3.down : Vector3.up) * ClimbDistance;

            // 1) Se acerca a la cuerda.
            Vector3 from = player.transform.position;
            yield return MovePlayer(player, body, from, transform.position, 0.25f);

            // 2) Baja (o sube) por la cuerda mientras la pantalla se funde a negro.
            SceneLoader.Fader.SetColor(Color.black, 0f);
            StartCoroutine(SceneLoader.Fader.FadeTo(1f, 0.6f));
            yield return MovePlayer(player, body, transform.position, transform.position + climb, 0.6f);

            // 3) Con la pantalla en negro: texto, cambio de lugar y de límites de cámara.
            yield return SceneLoader.Fader.ShowTitle(transitionText, 0.7f);
            Vector3 arrivalStart = landing.position - climb;
            Teleport(player, body, arrivalStart);

            // 4) Termina de bajar en el otro espacio mientras vuelve la imagen.
            StartCoroutine(SceneLoader.Fader.FadeTo(0f, 0.6f));
            yield return MovePlayer(player, body, arrivalStart, landing.position, 0.6f);

            if (body != null) body.bodyType = originalType;
            GameplayLock.Pop();
            channels.Toast(arrivalMessage);
            traveling = false;
        }

        private void Teleport(GameObject player, Rigidbody2D body, Vector3 position)
        {
            Vector3 delta = position - player.transform.position;
            SetPosition(player, body, position);

            var confiner = FindAnyObjectByType<CinemachineConfiner2D>();
            if (confiner != null && destinationBounds != null)
            {
                confiner.m_BoundingShape2D = destinationBounds;
                confiner.InvalidateCache();
            }
            var vcam = FindAnyObjectByType<CinemachineVirtualCamera>();
            if (vcam != null) vcam.OnTargetObjectWarped(player.transform, delta);   // la cámara salta, no se desliza
        }

        private static IEnumerator MovePlayer(GameObject player, Rigidbody2D body, Vector3 a, Vector3 b, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetPosition(player, body, Vector3.Lerp(a, b, t / seconds));
                yield return null;
            }
            SetPosition(player, body, b);
        }

        private static void SetPosition(GameObject player, Rigidbody2D body, Vector3 position)
        {
            if (body != null) body.position = position;
            player.transform.position = position;
        }
    }
}
