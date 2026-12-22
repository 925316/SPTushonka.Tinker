namespace UnityEngine
{
    public partial class GUIStyleState
    {
        public Color textColor { get; set; }

        public Texture2D background { get; set; }
    }

    public partial class GUIStyle
    {
        public GUIStyle()
        {
        }

        public GUIStyle(GUIStyle other)
        {
        }

        public int fontSize { get; set; }

        public TextAnchor alignment { get; set; }

        public bool wordWrap { get; set; }

        public bool richText { get; set; }

        public GUIStyleState normal { get; set; }
    }

    public partial class GUIContent
    {
    }

    /// <summary>Immediate-mode drawing. Only the calls the ESP makes are declared.</summary>
    public static partial class GUI
    {
        public static Color color { get; set; }

        public static void Label(Rect position, string text)
        {
        }

        public static void Label(Rect position, string text, GUIStyle style)
        {
        }

        public static void Box(Rect position, string text)
        {
        }

        public static void Box(Rect position, string text, GUIStyle style)
        {
        }

        public static void DrawTexture(Rect position, Texture image)
        {
        }
    }
}

