namespace UnityEngine.EventSystems
{
    public class UIBehaviour : UnityEngine.MonoBehaviour
    {
    }

    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }

        public UnityEngine.GameObject currentSelectedGameObject { get; }
    }
}

namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.EventSystems.UIBehaviour
    {
        public UnityEngine.Color color { get; set; }
    }

    public class Image : Graphic
    {
    }

    public class Selectable : UnityEngine.EventSystems.UIBehaviour
    {
        public Graphic targetGraphic { get; set; }
    }

    public class Button : Selectable
    {
        /// <summary>Subclass of UnityEvent, so AddListener is inherited.</summary>
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent
        {
        }

        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    public class LayoutElement : UnityEngine.EventSystems.UIBehaviour
    {
        public float minWidth { get; set; }

        public float preferredWidth { get; set; }

        public float minHeight { get; set; }

        public float preferredHeight { get; set; }
    }
}
