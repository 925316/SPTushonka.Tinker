namespace TMPro
{
    /// <summary>Derives from Graphic in the real assembly, so color is set through Graphic.</summary>
    public partial class TMP_Text : UnityEngine.UI.Graphic
    {
        public string text { get; set; }

        public float fontSize { get; set; }

        public TextAlignmentOptions alignment { get; set; }
    }

    public partial class TextMeshProUGUI : TMP_Text
    {
    }

    public partial class TMP_InputField : UnityEngine.UI.Selectable
    {
    }
}

