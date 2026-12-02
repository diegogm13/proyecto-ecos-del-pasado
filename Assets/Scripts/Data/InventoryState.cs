using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Data
{
    [Serializable]
    public class ItemStack
    {
        public ItemDefinition item;
        public int count;
        public int charges;   // usos restantes (p. ej. tragos de la jícara)
    }

    /// <summary>
    /// Inventario de la partida como asset (GDD §4: 12 casillas, 10 por pila).
    /// Sobrevive a los cambios de escena sin DontDestroyOnLoad y lo observa la UI con OnChanged.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/State/Inventory", fileName = "ST_Inventario")]
    public class InventoryState : ScriptableObject
    {
        public const int Capacity = 12;

        [NonSerialized] private readonly List<ItemStack> slots = new();

        public event Action OnChanged;

        public IReadOnlyList<ItemStack> Slots => slots;

        /// <param name="startCharges">Usos iniciales de una pila nueva; -1 = los del objeto (la jícara se recoge vacía).</param>
        public int Add(ItemDefinition item, int amount = 1, int startCharges = -1)
        {
            int added = 0;
            foreach (ItemStack s in slots)
            {
                if (s.item != item || s.count >= item.maxStack) continue;
                int take = Mathf.Min(amount - added, item.maxStack - s.count);
                s.count += take;
                added += take;
                if (added == amount) break;
            }

            while (added < amount && slots.Count < Capacity)
            {
                int take = Mathf.Min(amount - added, item.maxStack);
                slots.Add(new ItemStack { item = item, count = take, charges = startCharges >= 0 ? startCharges : item.charges });
                added += take;
            }

            if (added > 0) OnChanged?.Invoke();
            return added;
        }

        public bool Remove(ItemDefinition item, int amount = 1)
        {
            if (Count(item) < amount) return false;
            for (int i = slots.Count - 1; i >= 0 && amount > 0; i--)
            {
                if (slots[i].item != item) continue;
                int take = Mathf.Min(amount, slots[i].count);
                slots[i].count -= take;
                amount -= take;
                if (slots[i].count == 0) slots.RemoveAt(i);
            }
            OnChanged?.Invoke();
            return true;
        }

        public int Count(ItemDefinition item)
        {
            int total = 0;
            foreach (ItemStack s in slots)
                if (s.item == item) total += s.count;
            return total;
        }

        public bool Has(ItemDefinition item) => Count(item) > 0;

        public ItemStack Find(ItemDefinition item) => slots.Find(s => s.item == item);

        public void NotifyChanged() => OnChanged?.Invoke();

        // Arma equipada (GDD §4: el clic izquierdo usa el objeto equipado o da un golpe si no hay ninguno).
        [NonSerialized] private ItemDefinition equipped;

        public ItemDefinition Equipped => equipped != null && Has(equipped) ? equipped : null;

        public void Equip(ItemDefinition item)
        {
            equipped = item;
            OnChanged?.Invoke();
        }

        public void ResetState()
        {
            slots.Clear();
            equipped = null;
            OnChanged?.Invoke();
        }

        private void OnEnable()
        {
            slots.Clear();
            equipped = null;
        }
    }
}
