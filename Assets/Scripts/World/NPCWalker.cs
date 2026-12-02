using System.Collections;
using UnityEngine;

namespace Ecos.World
{
    /// <summary>
    /// Hace que un personaje recorra una ruta (viñeta 12: Sak Nikte' guía a Emiliano por el sacbé).
    /// Espera si el jugador se queda muy atrás.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class NPCWalker : MonoBehaviour
    {
        private static readonly int FaceX = Animator.StringToHash("FaceX");
        private static readonly int FaceY = Animator.StringToHash("FaceY");
        private static readonly int Speed = Animator.StringToHash("Speed");

        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float speed = 2.4f;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform waitFor;
        [SerializeField] private float maxLead = 4.5f;

        private Rigidbody2D rb;

        public bool Arrived { get; private set; }

        private void Awake() => rb = GetComponent<Rigidbody2D>();

        public void Walk() => StartCoroutine(Follow());

        private IEnumerator Follow()
        {
            foreach (Transform wp in waypoints)
            {
                while (((Vector2)wp.position - rb.position).sqrMagnitude > 0.01f)
                {
                    bool wait = waitFor != null && Vector2.Distance(waitFor.position, rb.position) > maxLead;
                    Vector2 dir = ((Vector2)wp.position - rb.position).normalized;
                    if (!wait) rb.MovePosition(Vector2.MoveTowards(rb.position, wp.position, speed * Time.fixedDeltaTime));
                    Animate(wait ? Vector2.zero : dir);
                    yield return new WaitForFixedUpdate();
                }
            }
            Animate(Vector2.zero);
            Arrived = true;
        }

        private void Animate(Vector2 dir)
        {
            if (animator == null) return;
            animator.SetFloat(Speed, dir.sqrMagnitude > 0f ? 1f : 0f);
            if (dir.sqrMagnitude <= 0f) return;
            Vector2 face = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? new Vector2(Mathf.Sign(dir.x), 0f) : new Vector2(0f, Mathf.Sign(dir.y));
            animator.SetFloat(FaceX, face.x);
            animator.SetFloat(FaceY, face.y);
        }
    }
}
