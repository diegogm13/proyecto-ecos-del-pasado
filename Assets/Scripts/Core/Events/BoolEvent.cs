using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Canal de evento con un parámetro bool (p. ej. mostrar u ocultar el HUD).</summary>
    [CreateAssetMenu(menuName = "Ecos/Events/Bool Event", fileName = "BE_NuevoEvento")]
    public class BoolEvent : TypedGameEvent<bool> { }
}
