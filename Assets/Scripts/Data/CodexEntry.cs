using UnityEngine;

namespace Ecos.Data
{
    /// <summary>Ficha del Códice (GDD §4): nombre, uso y ficha cultural breve de 40 a 60 palabras.</summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Codex Entry", fileName = "CX_NuevaEntrada")]
    public class CodexEntry : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string usage;
        [TextArea(4, 8)] public string culturalNote;
        public Sprite illustration;
        public int scoreOnDiscover = 100;
    }
}
