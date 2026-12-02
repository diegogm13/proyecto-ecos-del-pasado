using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Canal de evento con un parámetro Vector2. Cada clase vive en su propio archivo: Unity lo exige para ScriptableObjects.</summary>
    [CreateAssetMenu(menuName = "Ecos/Events/Vector2 Event", fileName = "VE_NuevoEvento")]
    public class Vector2Event : TypedGameEvent<Vector2> { }
}
