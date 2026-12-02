using System.Collections.Generic;
using Ecos.Core;
using Ecos.Data;
using Ecos.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// Inventario y Códice (Tab, GDD §4). 12 casillas; los objetos desconocidos se ven como
    /// silueta gris "???" (viñeta 07). Clic para usar. Pausa el juego mientras está abierto.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailBody;
        [SerializeField] private TMP_Text codexList;
        [SerializeField] private TMP_Text codexProgress;

        private InputAction toggle, cancel;
        private readonly List<Image> icons = new();
        private readonly List<TMP_Text> counts = new();
        private bool open;

        public bool IsOpen => open;

        private void Awake()
        {
            toggle = actions.FindAction("Gameplay/Inventory", true);
            cancel = actions.FindAction("UI/Cancel", true);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                icons.Add(slotButtons[i].transform.Find("Icono").GetComponent<Image>());
                counts.Add(slotButtons[i].GetComponentInChildren<TMP_Text>());
                slotButtons[i].onClick.AddListener(() => UseSlot(index));
                AddHover(slotButtons[i].gameObject, index);
            }
            SetOpen(false, force: true);
        }

        private void OnEnable()
        {
            toggle.performed += OnToggle;
            cancel.performed += OnCancel;
            channels.inventory.OnChanged += Refresh;
        }

        private void OnDisable()
        {
            toggle.performed -= OnToggle;
            cancel.performed -= OnCancel;
            channels.inventory.OnChanged -= Refresh;
            if (open) SetOpen(false, force: true);
        }

        private void OnToggle(InputAction.CallbackContext _)
        {
            // No abrir encima de un diálogo o de la pausa.
            if (!open && GameplayLock.IsLocked) return;
            SetOpen(!open);
        }

        private void OnCancel(InputAction.CallbackContext ctx)
        {
            // Tab está asignado también a Cancel: se ignora para no cerrar y reabrir en el mismo cuadro.
            if (open && ctx.control.name != "tab") SetOpen(false);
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
            if (open) { GameplayLock.Push(); Refresh(); ShowDetail(-1); }
            else if (wasOpen) GameplayLock.Pop();
        }

        private void Refresh()
        {
            IReadOnlyList<ItemStack> slots = channels.inventory.Slots;
            for (int i = 0; i < slotButtons.Length; i++)
            {
                bool has = i < slots.Count;
                icons[i].enabled = has;
                counts[i].text = string.Empty;
                if (!has) continue;
                ItemStack s = slots[i];
                bool known = channels.codex.IsKnown(s.item);
                icons[i].sprite = known ? s.item.icon : s.item.silhouette;
                if (s.item.use == ItemUse.Drink && known) counts[i].text = $"{s.charges}/{s.item.charges}";
                else if (s.count > 1) counts[i].text = s.count.ToString();
            }

            CodexState codex = channels.codex;
            codexProgress.text = $"CÓDICE  {codex.Discovered.Count}/{codex.Total}";
            var lines = new System.Text.StringBuilder();
            foreach (CodexEntry e in codex.allEntries)
                lines.AppendLine(codex.IsKnown(e) ? $"<color=#7FE0B0>●</color> {e.title}" : "<color=#777777>○ ???</color>");
            codexList.text = lines.ToString();
        }

        private void ShowDetail(int index)
        {
            IReadOnlyList<ItemStack> slots = channels.inventory.Slots;
            if (index < 0 || index >= slots.Count)
            {
                detailTitle.text = "Inventario";
                detailBody.text = "Pasa el cursor sobre un objeto para ver qué es. Haz clic para usarlo.\n<size=80%>Tab o Esc para cerrar.</size>";
                return;
            }
            ItemStack s = slots[index];
            bool known = channels.codex.IsKnown(s.item);
            detailTitle.text = known ? s.item.displayName : "???";
            detailBody.text = known
                ? (s.item.codexEntry != null ? s.item.codexEntry.usage : DescribeUse(s.item))
                : "No sabes qué es ni cómo se usa. Quizá alguien de aquí lo conozca.";
        }

        private static string DescribeUse(ItemDefinition item) => item.use switch
        {
            ItemUse.Eat => $"Comida: +{item.amount:0} de hambre.",
            ItemUse.Drink => $"Bebida: +{item.amount:0} de sed.",
            ItemUse.None => "Se puede lanzar con clic derecho para hacer ruido.",
            _ => string.Empty
        };

        private void UseSlot(int index)
        {
            IReadOnlyList<ItemStack> slots = channels.inventory.Slots;
            if (index >= slots.Count) return;
            channels.Toast(ItemUseService.Use(slots[index], channels));
            Refresh();
            ShowDetail(index);
        }

        private void AddHover(GameObject go, int index)
        {
            var trigger = go.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => ShowDetail(index));
            trigger.triggers.Add(entry);
        }
    }
}
