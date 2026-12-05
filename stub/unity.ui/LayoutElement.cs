namespace UnityEngine.EventSystems
{
    /// <summary>Shape of UnityEngine.EventSystems.UIBehaviour, the LayoutElement base.</summary>
    public class UIBehaviour : UnityEngine.MonoBehaviour
    {
    }
}

namespace UnityEngine.UI
{
    /// <summary>
    /// Shape of UnityEngine.UI.LayoutElement. QuestPass sets <see cref="minWidth"/> on the
    /// cloned button.
    /// </summary>
    public class LayoutElement : UnityEngine.EventSystems.UIBehaviour
    {
        public float minWidth { get; set; }
    }
}
