using Ecos.Core;
using UnityEngine;

namespace Ecos.Data
{
    /// <summary>Canal para solicitar o anunciar el fin de una conversación sin acoplar NPC y UI.</summary>
    [CreateAssetMenu(menuName = "Ecos/Events/Dialogue Event", fileName = "DE_NuevoEvento")]
    public class DialogueEvent : TypedGameEvent<DialogueData> { }
}
