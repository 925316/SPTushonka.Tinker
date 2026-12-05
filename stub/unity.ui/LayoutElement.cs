namespace UnityEngine.EventSystems
{
    /// <summary>Shape of UnityEngine.EventSystems.UIBehaviour, the uGUI component base.</summary>
    public class UIBehaviour : UnityEngine.MonoBehaviour
    {
    }
}

namespace UnityEngine.UI
{
    /// <summary>Shape of UnityEngine.UI.Graphic, the drawable base of every uGUI widget.</summary>
    public class Graphic : UnityEngine.EventSystems.UIBehaviour
    {
        public UnityEngine.Color color { get; set; }
    }

    /// <summary>
    /// Shape of UnityEngine.UI.Image, used as the background of the hand-built fallback
    /// button.
    /// </summary>
    public class Image : Graphic
    {
    }

    /// <summary>Shape of UnityEngine.UI.Selectable.</summary>
    public class Selectable : UnityEngine.EventSystems.UIBehaviour
    {
        public Graphic targetGraphic { get; set; }
    }

    /// <summary>
    /// Shape of UnityEngine.UI.Button. <see cref="onClick"/> returns a subclass of
    /// UnityEvent, so AddListener is the inherited member.
    /// </summary>
    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent
        {
        }

        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
    }

    /// <summary>
    /// Shape of UnityEngine.UI.LayoutElement. QuestPass sets the width so the SKIP button
    /// matches the handover button it was cloned from.
    /// </summary>
    public class LayoutElement : UnityEngine.EventSystems.UIBehaviour
    {
        public float minWidth { get; set; }

        public float preferredWidth { get; set; }

        public float minHeight { get; set; }

        public float preferredHeight { get; set; }
    }
}
