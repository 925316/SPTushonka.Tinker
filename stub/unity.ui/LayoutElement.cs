namespace UnityEngine.EventSystems
{
    public partial class UIBehaviour : UnityEngine.MonoBehaviour
    {
    }

    public partial class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }

        public UnityEngine.GameObject currentSelectedGameObject { get; }
    }
}

namespace UnityEngine.UI
{
    public partial class Graphic : UnityEngine.EventSystems.UIBehaviour
    {
        public UnityEngine.Color color { get; set; }
    }

    public partial class Image : Graphic
    {
    }

    public partial class Selectable : UnityEngine.EventSystems.UIBehaviour
    {
        public Graphic targetGraphic { get; set; }
    }

    public partial class Button : Selectable
    {
        /// <summary>Subclass of UnityEvent, so AddListener is inherited.</summary>
        public partial class ButtonClickedEvent : UnityEngine.Events.UnityEvent
        {
        }

        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    public partial class LayoutElement : UnityEngine.EventSystems.UIBehaviour
    {
        public float minWidth { get; set; }

        public float preferredWidth { get; set; }

        public float minHeight { get; set; }

        public float preferredHeight { get; set; }
    }
}

