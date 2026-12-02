using Ecos.Core;
using Ecos.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>Pausa con Esc (GDD §4): Reanudar, Menú principal y Salir.</summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private InventoryUI inventory;

        private InputAction pause;
        private bool open;

        private void Awake()
        {
            pause = actions.FindAction("Gameplay/Pause", true);
            resumeButton.onClick.AddListener(() => SetOpen(false));
            menuButton.onClick.AddListener(GoToMenu);
            quitButton.onClick.AddListener(Quit);
            SetOpen(false, force: true);
        }

        private void OnEnable() => pause.performed += OnPause;

        private void OnDisable()
        {
            pause.performed -= OnPause;
            if (open) SetOpen(false, force: true);
        }

        private void OnPause(InputAction.CallbackContext _)
        {
            if (inventory != null && inventory.IsOpen) return;   // Esc cierra primero el inventario
            if (!open && GameplayLock.IsLocked) return;           // no pausar durante un diálogo o cinemática
            SetOpen(!open);
        }

        private void SetOpen(bool value, bool force = false)
        {
            if (open == value && !force) return;
            bool wasOpen = open;
            open = value;
            group.alpha = open ? 1f : 0f;
            group.blocksRaycasts = open;
            group.interactable = open;
            Time.timeScale = open ? 0f : 1f;
            if (open) { GameplayLock.Push(); resumeButton.Select(); }
            else if (wasOpen) GameplayLock.Pop();
        }

        private void GoToMenu()
        {
            GameplayDirector.RunInProgress = false;
            SceneLoader.Load(SceneLoader.MainMenu);
        }

        private static void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
