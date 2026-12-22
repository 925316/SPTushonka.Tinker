#pragma warning disable CS0108
namespace UnityEngine
{
    /// <summary>Real struct in the interop dll. Only the members the ESP binds are declared.</summary>
    public partial struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 zero
        {
            get { return new Vector3(0f, 0f, 0f); }
        }

        public static Vector3 one
        {
            get { return new Vector3(1f, 1f, 1f); }
        }

        public static Vector3 up
        {
            get { return new Vector3(0f, 1f, 0f); }
        }

        public float magnitude
        {
            get { return Mathf.Sqrt(x * x + y * y + z * z); }
        }

        public float sqrMagnitude
        {
            get { return x * x + y * y + z * z; }
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        }

        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        }

        public static Vector3 operator *(Vector3 a, float d)
        {
            return new Vector3(a.x * d, a.y * d, a.z * d);
        }
    }

    /// <summary>Real struct in the interop dll.</summary>
    public partial struct Rect
    {
        public Rect(float x, float y, float width, float height)
        {
            this = default;
        }
    }

    public partial class Camera : Behaviour
    {
        public float fieldOfView { get; set; }

        public float orthographicSize { get; set; }

        public bool orthographic { get; set; }

        public static Camera main
        {
            get { return null!; }
        }

        /// <summary>Projects a world position into screen space; z &lt; 0 means it is behind the camera.</summary>
        public Vector3 WorldToScreenPoint(Vector3 position)
        {
            return default;
        }
    }

    public static partial class Mathf
    {
        public static float Sqrt(float f)
        {
            return 0f;
        }

        public static float Abs(float f)
        {
            return 0f;
        }

        public static float Min(float a, float b)
        {
            return 0f;
        }

        public static float Max(float a, float b)
        {
            return 0f;
        }

        public static float Clamp(float value, float min, float max)
        {
            return 0f;
        }

        public static float Clamp01(float value)
        {
            return 0f;
        }

        public static float Lerp(float a, float b, float t)
        {
            return 0f;
        }

        public static float Round(float f)
        {
            return 0f;
        }

        public static int RoundToInt(float f)
        {
            return 0;
        }

        public static float Floor(float f)
        {
            return 0f;
        }

        public static float Ceil(float f)
        {
            return 0f;
        }
    }

    public static partial class Time
    {
        public static float deltaTime
        {
            get { return 0f; }
        }

        public static float unscaledDeltaTime
        {
            get { return 0f; }
        }

        public static float time
        {
            get { return 0f; }
        }

        public static float unscaledTime
        {
            get { return 0f; }
        }

        public static float realtimeSinceStartup
        {
            get { return 0f; }
        }
    }

    public static partial class Screen
    {
        public static int width
        {
            get { return 0; }
        }

        public static int height
        {
            get { return 0; }
        }
    }

    /// <summary>Real enum; only RGBA32 is used (value 4).</summary>
    public enum TextureFormat
    {
        Alpha8 = 1,
        RGB24 = 3,
        RGBA32 = 4,
        ARGB32 = 5,
        RGB565 = 7,
    }

    public partial class Texture : Object
    {
    }

    public partial class Texture2D : Texture
    {
        public Texture2D(int width, int height)
        {
        }

        public Texture2D(int width, int height, TextureFormat format, bool mipChain)
        {
        }

        public static Texture2D whiteTexture
        {
            get { return null!; }
        }

        public int width
        {
            get { return 0; }
        }

        public int height
        {
            get { return 0; }
        }

        public void SetPixels32(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32> colors)
        {
        }

        public void Apply()
        {
        }
    }

    /// <summary>Real struct; r/g/b/a are bytes.</summary>
    public partial struct Color32
    {
        public byte r;
        public byte g;
        public byte b;
        public byte a;

        public Color32(byte r, byte g, byte b, byte a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    public partial class Renderer : Component
    {
        public Material material { get; set; }

        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode { get; set; }

        public bool receiveShadows { get; set; }
    }

    public partial class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }

        public Color color { get; set; }
    }

    /// <summary>Real struct in UnityEngine.CoreModule; only stored/assigned here (billboarding).</summary>
    public partial struct Quaternion
    {
        public float x;
        public float y;
        public float z;
        public float w;

        public static Quaternion identity
        {
            get { return new Quaternion { x = 0f, y = 0f, z = 0f, w = 1f }; }
        }
    }

    /// <summary>Values are baked into call sites; keep the real numeric values.</summary>
    public enum LightType
    {
        Spot = 0,
        Directional = 1,
        Point = 2,
        Area = 3,
        Disc = 4,
    }

    public enum LightShadows
    {
        None = 0,
        Hard = 1,
        Soft = 2,
    }

    public enum LightRenderMode
    {
        Auto = 0,
        ForcePixel = 1,
        ForceVertex = 2,
    }

    /// <summary>Real type in UnityEngine.CoreModule. Only the members the glow uses are declared.</summary>
    public partial class Light : Behaviour
    {
        public LightType type { get; set; }

        public Color color { get; set; }

        public float range { get; set; }

        public float intensity { get; set; }

        public LightShadows shadows { get; set; }

        public LightRenderMode renderMode { get; set; }
    }
}
