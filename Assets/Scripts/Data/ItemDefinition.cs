using UnityEngine;

namespace Ecos.Data
{
    public enum ItemUse
    {
        None,
        Drink,        // jícara: tragos de agua
        Eat,          // frutos, camote, waaj
        Weapon,       // cuchillo, antorcha: daño al atacar
        Tool,         // coa, hacha: interacción con el escenario
        Currency,     // cacao
        KeyItem       // fragmento de jade
    }

    /// <summary>
    /// Definición de un objeto (GDD §8 y §10). Si tiene CodexEntry, aparece como "???"
    /// y no se puede usar hasta que el Códice lo registre.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Item Definition", fileName = "IT_NuevoObjeto")]
    public class ItemDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public Sprite silhouette;
        [Range(1, 10)] public int maxStack = 10;

        [Header("Uso")]
        public ItemUse use = ItemUse.None;
        [Tooltip("Hambre/sed recuperada, daño del arma o cargas de la jícara.")]
        public float amount;
        public int charges;

        [Header("Conocimiento")]
        [Tooltip("Si se asigna, el objeto es desconocido hasta identificarlo.")]
        public CodexEntry codexEntry;

        [Header("Recompensa")]
        public int scoreOnPickup = 10;

        public bool RequiresIdentification => codexEntry != null;
    }
}
