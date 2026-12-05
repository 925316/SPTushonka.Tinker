namespace TMPro
{
    /// <summary>
    /// Shape of TMPro.TMP_Text. Derives from Graphic in the real assembly (via
    /// MaskableGraphic), which is why the label's color is set through Graphic.
    /// </summary>
    public class TMP_Text : UnityEngine.UI.Graphic
    {
        public string text { get; set; }

        public float fontSize { get; set; }

        public TextAlignmentOptions alignment { get; set; }
    }

    /// <summary>Shape of TMPro.TextMeshProUGUI, the label of the hand-built fallback button.</summary>
    public class TextMeshProUGUI : TMP_Text
    {
    }
}
