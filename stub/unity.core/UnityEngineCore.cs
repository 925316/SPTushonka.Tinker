using Il2CppInterop.Runtime.InteropTypes;

namespace UnityEngine
{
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

        public void SetActive(bool value)
        {
        }
    }

    public class Transform : Component
    {
        public Transform parent { get; set; }

        public Transform Find(string n)
        {
            return null;
        }

        public void SetParent(Transform p)
        {
        }

        public void SetParent(Transform parent, bool worldPositionStays)
        {
        }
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
            return null;
        }

        public void Invoke()
        {
        }
    }
}
