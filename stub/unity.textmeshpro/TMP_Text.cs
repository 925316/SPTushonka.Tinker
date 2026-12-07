namespace TMPro
{
    /// <summary>Derives from Graphic in the real assembly, so color is set through Graphic.</summary>
    public class TMP_Text : UnityEngine.UI.Graphic
    {
        public string text { get; set; }

        public float fontSize { get; set; }

        public TextAlignmentOptions alignment { get; set; }
    }

    public class TextMeshProUGUI : TMP_Text
    {
    }

    public class TMP_InputField : UnityEngine.UI.Selectable
    {
        public bool isFocused { get; }
    }
}
