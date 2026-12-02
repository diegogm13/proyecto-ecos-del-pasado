using System;
using Ecos.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ecos.Player
{
    /// <summary>
    /// Traduce el asset EcosControls a eventos simples. Las acciones de juego se ignoran
    /// mientras GameplayLock está activo (diálogos, pausa, muerte); las de UI siempre llegan.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputAction move, run, crouch, interact, attack, throwStone, inventory, pause, submit, cancel;

        public event Action InteractPressed;
        public event Action AttackPressed;
        public event Action ThrowPressed;
        public event Action InventoryPressed;
        public event Action PausePressed;
        public event Action SubmitPressed;
        public event Action CancelPressed;

        public Vector2 Move => GameplayLock.IsLocked ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        public bool RunHeld => !GameplayLock.IsLocked && run.IsPressed();
        public bool CrouchHeld => !GameplayLock.IsLocked && crouch.IsPressed();

        private void Awake()
        {
            InputActionMap gameplay = actions.FindActionMap("Gameplay", true);
            InputActionMap ui = actions.FindActionMap("UI", true);
            move = gameplay.FindAction("Move", true);
            run = gameplay.FindAction("Run", true);
            crouch = gameplay.FindAction("Crouch", true);
            interact = gameplay.FindAction("Interact", true);
            attack = gameplay.FindAction("Attack", true);
            throwStone = gameplay.FindAction("Throw", true);
            inventory = gameplay.FindAction("Inventory", true);
            pause = gameplay.FindAction("Pause", true);
            submit = ui.FindAction("Submit", true);
            cancel = ui.FindAction("Cancel", true);
        }

        private void OnEnable()
        {
            actions.Enable();
            interact.performed += OnInteract;
            attack.performed += OnAttack;
            throwStone.performed += OnThrow;
            inventory.performed += OnInventory;
            pause.performed += OnPause;
            submit.performed += OnSubmit;
            cancel.performed += OnCancel;
        }

        private void OnDisable()
        {
            interact.performed -= OnInteract;
            attack.performed -= OnAttack;
            throwStone.performed -= OnThrow;
            inventory.performed -= OnInventory;
            pause.performed -= OnPause;
            submit.performed -= OnSubmit;
            cancel.performed -= OnCancel;
        }

        private void OnInteract(InputAction.CallbackContext _) { if (!GameplayLock.IsLocked) InteractPressed?.Invoke(); }
        private void OnAttack(InputAction.CallbackContext _) { if (!GameplayLock.IsLocked) AttackPressed?.Invoke(); }
        private void OnThrow(InputAction.CallbackContext _) { if (!GameplayLock.IsLocked) ThrowPressed?.Invoke(); }
        private void OnInventory(InputAction.CallbackContext _) => InventoryPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnSubmit(InputAction.CallbackContext _) => SubmitPressed?.Invoke();
        private void OnCancel(InputAction.CallbackContext _) => CancelPressed?.Invoke();
    }
}
