using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace UnityEngine
{
    /// <summary>Real struct in the interop dll (IsValueType=true), unlike EFT.MongoID.</summary>
    public partial struct Vector2
    {
        public float x;
        public float y;

        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public static Vector2 zero
        {
            get { return new Vector2(0f, 0f); }
        }

        public static Vector2 one
        {
            get { return new Vector2(1f, 1f); }
        }
    }

    /// <summary>Real struct in the interop dll.</summary>
    public partial struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public static Color white
        {
            get { return new Color(1f, 1f, 1f, 1f); }
        }

        public static Color operator *(Color a, float b)
        {
            return new Color(a.r * b, a.g * b, a.b * b, a.a * b);
        }
    }

    public partial class Object : Il2CppObjectBase
    {
        public string name { get; set; }

        public HideFlags hideFlags { get; set; }

        public int GetInstanceID()
        {
            return 0;
        }

        public static bool operator ==(Object x, Object y)
        {
            return ReferenceEquals(x, y);
        }

        public static bool operator !=(Object x, Object y)
        {
            return !ReferenceEquals(x, y);
        }

        public static T Instantiate<T>(T original, Transform parent) where T : Object
        {
            return original;
        }

        public static void DontDestroyOnLoad(Object target)
        {
        }

        public static void Destroy(Object obj)
        {
        }

        public override bool Equals(object other)
        {
            return ReferenceEquals(this, other);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            return name;
        }
    }

    /// <summary>Values are baked into call sites.</summary>
    public enum KeyCode
    {
        F = 102,
        O = 111,
        RightShift = 303,
        LeftShift = 304,
        RightControl = 305,
        LeftControl = 306,
    }

    public partial class Component : Object
    {
        public Transform transform { get; }

        public GameObject gameObject { get; }

        public T GetComponent<T>()
        {
            return default!;
        }

        public T GetComponentInParent<T>()
        {
            return default!;
        }

        public T GetComponentInParent<T>(bool includeInactive)
        {
            return default!;
        }

        public T GetComponentInChildren<T>(bool includeInactive) where T : Object
        {
            return null!;
        }

        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive)
            where T : Object
        {
            return null!;
        }
    }

    public partial class Behaviour : Component
    {
        public bool enabled { get; set; }
    }

    public partial class MonoBehaviour : Behaviour
    {
        /// <summary>Keeps the implicit parameterless ctor available alongside the generated IntPtr one.</summary>
        public MonoBehaviour()
        {
        }
    }

    public partial class GameObject : Object
    {
        public bool activeInHierarchy { get; }

        /// <summary>A GameObject always has a Transform, so UI components must go through this ctor.</summary>
        public GameObject(string name, Il2CppSystem.Type[] components)
        {
        }

        public GameObject(string name)
        {
        }

        public Transform transform { get; }

        /// <summary>Injected managed MonoBehaviours are attached through this.</summary>
        public T AddComponent<T>()
            where T : Component
        {
            return default!;
        }

        public T GetComponent<T>()
        {
            return default!;
        }

        public T GetComponentInParent<T>()
        {
            return default!;
        }

        public T GetComponentInParent<T>(bool includeInactive)
        {
            return default!;
        }

        public void SetActive(bool value)
        {
        }
    }

    public partial class Transform : Component
    {
        public Transform parent { get; set; }

        public Transform root { get; }

        public Vector3 position { get; set; }

        public Vector3 localPosition { get; set; }

        public Vector3 localScale { get; set; }

        public Quaternion rotation { get; set; }

        public Quaternion localRotation { get; set; }

        public Transform Find(string n)
        {
            return null!;
        }

        public void SetParent(Transform parent, bool worldPositionStays)
        {
        }
    }

    public partial class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }

        public Vector2 anchorMax { get; set; }

        public Vector2 pivot { get; set; }

        public Vector2 anchoredPosition { get; set; }

        public Vector2 sizeDelta { get; set; }

        public Vector2 offsetMin { get; set; }

        public Vector2 offsetMax { get; set; }
    }

    public partial class Sprite : Object
    {
        /// <summary>Real: Sprite.Create(Texture2D, Rect, Vector2), pixelsPerUnit defaults to 100.</summary>
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot)
        {
            return null!;
        }
    }

    /// <summary>Real struct in UnityEngine.CoreModule; only GetMask is used (layer-name -> mask).</summary>
    public partial struct LayerMask
    {
        public static int GetMask(params string[] layerNames)
        {
            return 0;
        }
    }

    /// <summary>Real struct in UnityEngine.CoreModule; only center/extents are read (collider anchor).</summary>
    public partial struct Bounds
    {
        public Vector3 center { get; set; }

        public Vector3 size { get; set; }

        public Vector3 extents { get; set; }
    }

    /// <summary>Real enum; values baked into call sites.</summary>
    public enum HideFlags
    {
        None = 0,
        HideInHierarchy = 1,
        HideInInspector = 2,
        DontSaveInEditor = 4,
        NotEditable = 8,
        DontSaveInBuild = 16,
        DontUnloadUnusedAsset = 32,
        DontSave = 52,
        HideAndDontSave = 61,
    }

    /// <summary>Real type in UnityEngine.CoreModule; only the members the glow quad binds are declared.</summary>
    public partial class Mesh : Object
    {
        public Mesh()
        {
        }

        public Il2CppStructArray<Vector3> vertices { get; set; }

        public Il2CppStructArray<Vector2> uv { get; set; }

        public Il2CppStructArray<int> triangles { get; set; }

        public void RecalculateBounds()
        {
        }
    }

    public partial class MeshFilter : Component
    {
        public Mesh sharedMesh { get; set; }
    }

    /// <summary>Introduces a mesh quad instead of a SpriteRenderer, which is what actually renders in 5.0.</summary>
    public partial class MeshRenderer : Renderer
    {
    }

    public partial class Shader : Object
    {
        public static Shader Find(string name)
        {
            return null!;
        }
    }

    public partial class Material : Object
    {
        public Material(Shader shader)
        {
        }

        public Texture mainTexture { get; set; }

        public Color color { get; set; }

        public void EnableKeyword(string keyword)
        {
        }

        public void SetFloat(string name, float value)
        {
        }

        public void SetColor(string name, Color value)
        {
        }
    }
}

namespace UnityEngine.Rendering
{
    /// <summary>Real enum in UnityEngine.CoreModule; values baked into call sites.</summary>
    public enum ShadowCastingMode
    {
        Off = 0,
        On = 1,
        TwoSided = 2,
        ShadowsOnly = 3,
    }
}

namespace UnityEngine.Events
{
    public partial class UnityEventBase : UnityEngine.Object
    {
        public void RemoveAllListeners()
        {
        }
    }

    public partial class UnityEvent : UnityEventBase
    {
        public void AddListener(UnityAction call)
        {
        }
    }

    /// <summary>Class, not a delegate: the real type converts from System.Action via op_Implicit.</summary>
    public partial class UnityAction : System.Object
    {
        public static implicit operator UnityAction(System.Action action)
        {
            return null!;
        }

        public void Invoke()
        {
        }
    }
}

