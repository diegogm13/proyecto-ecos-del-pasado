using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Canal de evento con un parámetro int. Cada clase vive en su propio archivo: Unity lo exige para ScriptableObjects.</summary>
    [CreateAssetMenu(menuName = "Ecos/Events/Int Event", fileName = "IE_NuevoEvento")]
    public class IntEvent : TypedGameEvent<int> { }
}
