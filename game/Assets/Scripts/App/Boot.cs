using UnityEngine;

namespace HotMitts
{
    /// <summary>The only object in the scene. Starts everything.</summary>
    public class Boot : MonoBehaviour { void Awake() => gameObject.AddComponent<App>(); }
}
