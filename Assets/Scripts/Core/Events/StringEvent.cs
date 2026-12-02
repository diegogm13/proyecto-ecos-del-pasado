using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Canal de evento con un parámetro string. Cada clase vive en su propio archivo: Unity lo exige para ScriptableObjects.</summary>
    [CreateAssetMenu(menuName = "Ecos/Events/String Event", fileName = "SE_NuevoEvento")]
    public class StringEvent : TypedGameEvent<string> { }
}
