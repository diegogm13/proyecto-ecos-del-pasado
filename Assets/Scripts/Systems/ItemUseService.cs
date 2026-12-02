using Ecos.Data;

namespace Ecos.Systems
{
    /// <summary>
    /// Reglas de uso de objetos (GDD §4 y §10). Un objeto desconocido no se puede usar
    /// hasta que el Códice lo registra (viñeta 07).
    /// </summary>
    public static class ItemUseService
    {
        public static string Use(ItemStack stack, GameChannels ch)
        {
            ItemDefinition item = stack.item;
            if (!ch.codex.IsKnown(item))
                return "Objeto desconocido: no se puede usar. Busca a alguien que lo conozca.";

            switch (item.use)
            {
                case ItemUse.Drink:
                    if (stack.charges <= 0) return $"{item.displayName} está vacía. Llénala en el cenote.";
                    stack.charges--;
                    ch.thirst.Add(item.amount);
                    ch.inventory.NotifyChanged();
                    return $"Bebiste de la {item.displayName} (+{item.amount:0} sed). Quedan {stack.charges} tragos.";

                case ItemUse.Eat:
                    ch.hunger.Add(item.amount);
                    ch.inventory.Remove(item, 1);
                    return $"Comiste {item.displayName} (+{item.amount:0} hambre).";

                case ItemUse.KeyItem:
                    return $"{item.displayName}: un objeto importante para volver a casa.";

                case ItemUse.Weapon:
                    if (ch.inventory.Equipped == item)
                    {
                        ch.inventory.Equip(null);
                        return $"Guardaste {item.displayName}. Clic izquierdo: golpe sin arma.";
                    }
                    ch.inventory.Equip(item);
                    return $"Equipaste {item.displayName}. Clic izquierdo para atacar ({item.amount:0} de daño).";

                case ItemUse.Tool:
                    return $"{item.displayName}: se usa sola en el lugar donde se necesita (pulsa E ahí).";

                case ItemUse.Currency:
                    return $"{item.displayName}: sirven como moneda para intercambiar.";

                default:
                    return "No puedes usar esto ahora.";
            }
        }
    }
}
