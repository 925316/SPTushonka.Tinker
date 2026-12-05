using Il2CppInterop.Runtime.InteropTypes;

namespace UnityEngine
{
    /// <summary>
    /// Shape of UnityEngine.Vector2. Value semantics confirmed against the interop dll
    /// (IsValueType=True), unlike EFT.MongoID which the generator emits as a class.
    /// </summary>
    public struct Vector2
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

    /// <summary>Shape of UnityEngine.Color, also a real value type in the interop dll.</summary>
    public struct Color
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
    }

    /// <summary>
    /// Shape of UnityEngine.Object. Null checks on it compile to op_Equality, and the
    /// generic Instantiate overloads are what clone the button prefab.
    /// </summary>
    public class Object : Il2CppObjectBase
    {
        public string name { get; set; }

        public static bool operator ==(Object x, Object y)
        {
            return ReferenceEquals(x, y);
        }

        public static bool operator !=(Object x, Object y)
        {
            return !ReferenceEquals(x, y);
        }

        public static T Instantiate<T>(T original) where T : Object
        {
            return original;
        }

        public static T Instantiate<T>(T original, Transform parent) where T : Object
        {
            return original;
        }

        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object
        {
            return original;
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

    public class Component : Object
    {
        public Transform transform { get; }

        public GameObject gameObject { get; }

        public T GetComponent<T>()
        {
            return default!;
        }

        /// <summary>Used when looking for a button template under the objective view.</summary>
        public T GetComponentInChildren<T>(bool includeInactive) where T : Object
        {
            return null!;
        }

        /// <summary>Used to sweep the whole quest window for any button at all.</summary>
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive)
            where T : Object
        {
            return null!;
        }
    }

    public class Behaviour : Component
    {
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class GameObject : Object
    {
        public bool activeSelf { get; }

        public GameObject()
        {
        }

        public GameObject(string name)
        {
        }

        /// <summary>
        /// The only way to create a UI object with the components it needs. A plain
        /// GameObject always carries a Transform, which cannot be replaced by a
        /// RectTransform afterwards, so the component list has to go through the ctor.
        /// </summary>
        public GameObject(string name, Il2CppSystem.Type[] components)
        {
        }

        public Transform transform { get; }

        public T GetComponent<T>()
        {
            return default!;
        }

        public void SetActive(bool value)
        {
        }
    }

    public class Transform : Component
    {
        public Transform parent { get; set; }

        public Transform root { get; }

        public Transform Find(string n)
        {
            return null!;
        }

        public void SetParent(Transform p)
        {
        }

        public void SetParent(Transform parent, bool worldPositionStays)
        {
        }
    }

    /// <summary>
    /// Shape of UnityEngine.RectTransform. The anchors/pivot are what dock a button to the
    /// right of the objective row when no handover button is available to clone.
    /// </summary>
    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }

        public Vector2 anchorMax { get; set; }

        public Vector2 pivot { get; set; }

        public Vector2 anchoredPosition { get; set; }

        public Vector2 sizeDelta { get; set; }

        public Vector2 offsetMin { get; set; }

        public Vector2 offsetMax { get; set; }
    }

    public class Sprite : Object
    {
    }
}

namespace UnityEngine.Events
{
    /// <summary>
    /// Shape of UnityEngine.Events.UnityEvent and its base. The plugin adds a lambda to
    /// OnClick and clears the listeners it cloned from the template.
    /// </summary>
    public class UnityEventBase : UnityEngine.Object
    {
        public void RemoveAllListeners()
        {
        }
    }

    public class UnityEvent : UnityEventBase
    {
        public void AddListener(UnityAction call)
        {
        }

        public void RemoveListener(UnityAction call)
        {
        }
    }

    /// <summary>
    /// Shape of UnityEngine.Events.UnityAction. In the real assembly it is not a plain
    /// delegate but a sealed MulticastDelegate subclass with an implicit conversion from a
    /// managed System.Action, which is how a lambda reaches native code. Mirroring that
    /// conversion makes the compiler emit the op_Implicit call the real type exposes.
    /// </summary>
    public class UnityAction : System.Object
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
