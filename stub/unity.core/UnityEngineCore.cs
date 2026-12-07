using Il2CppInterop.Runtime.InteropTypes;

namespace UnityEngine
{
    /// <summary>Real struct in the interop dll (IsValueType=true), unlike EFT.MongoID.</summary>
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

    /// <summary>Real struct in the interop dll.</summary>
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

        public static Color operator *(Color a, float b)
        {
            return new Color(a.r * b, a.g * b, a.b * b, a.a * b);
        }
    }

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

    /// <summary>Values are baked into call sites.</summary>
    public enum KeyCode
    {
        RightShift = 303,
        LeftShift = 304,
        RightControl = 305,
        LeftControl = 306,
    }

    public class Component : Object
    {
        public Transform transform { get; }

        public GameObject gameObject { get; }

        public T GetComponent<T>()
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

    public class Behaviour : Component
    {
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class GameObject : Object
    {
        public bool activeSelf { get; }

        public bool activeInHierarchy { get; }

        public GameObject()
        {
        }

        public GameObject(string name)
        {
        }

        /// <summary>A GameObject always has a Transform, so UI components must go through this ctor.</summary>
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

    /// <summary>Class, not a delegate: the real type converts from System.Action via op_Implicit.</summary>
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
