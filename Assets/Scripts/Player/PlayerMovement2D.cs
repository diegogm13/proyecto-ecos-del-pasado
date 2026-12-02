using Ecos.Data;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Movimiento top-down con Rigidbody2D (física en FixedUpdate) y parámetros para el
    /// Blend Tree 2D de 4 direcciones: FaceX/FaceY (dirección) y Speed (0 quieto, 1 camina, ~1.6 corre).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement2D : MonoBehaviour
    {
        private static readonly int FaceX = Animator.StringToHash("FaceX");
        private static readonly int FaceY = Animator.StringToHash("FaceY");
        private static readonly int Speed = Animator.StringToHash("Speed");

        [SerializeField] private CharacterStats stats;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visual;

        private Rigidbody2D rb;
        private Vector2 moveInput;
        private Vector2 knockbackVelocity;
        private float knockbackTimer;

        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool IsMoving { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public CharacterStats Stats => stats;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            moveInput = input != null ? input.Move : Vector2.zero;
            IsMoving = moveInput.sqrMagnitude > 0.01f;
            IsCrouching = input != null && input.CrouchHeld;
            IsRunning = IsMoving && !IsCrouching && input != null && input.RunHeld;

            if (IsMoving)
            {
                // Dirección dominante para 4 direcciones (el pixel art solo tiene 4 vistas).
                Facing = Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y)
                    ? new Vector2(Mathf.Sign(moveInput.x), 0f)
                    : new Vector2(0f, Mathf.Sign(moveInput.y));
            }

            if (animator != null)
            {
                animator.SetFloat(FaceX, Facing.x);
                animator.SetFloat(FaceY, Facing.y);
                animator.SetFloat(Speed, !IsMoving ? 0f : IsRunning ? 1.6f : IsCrouching ? 0.6f : 1f);
            }

            if (visual != null)
            {
                // Agacharse: silueta más baja como retroalimentación visual.
                float targetY = IsCrouching ? 0.82f : 1f;
                Vector3 s = visual.localScale;
                s.y = Mathf.MoveTowards(s.y, targetY, Time.deltaTime * 4f);
                visual.localScale = s;
            }
        }

        private void FixedUpdate()
        {
            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = knockbackVelocity;
                return;
            }

            float speed = IsRunning ? stats.runSpeed : IsCrouching ? stats.crouchSpeed : stats.walkSpeed;
            rb.linearVelocity = moveInput * speed;
        }

        public void ApplyKnockback(Vector2 direction, float force, float duration = 0.15f)
        {
            knockbackVelocity = direction.normalized * force;
            knockbackTimer = duration;
        }

        public void Teleport(Vector2 position)
        {
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            knockbackTimer = 0f;
        }
    }
}
