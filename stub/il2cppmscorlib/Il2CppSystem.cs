namespace Il2CppSystem
{
    /// <summary>No Il2CppObjectBase base: referencing that assembly here would be a build cycle.</summary>
    public class Object
    {
    }

    public class Type : Object
    {
    }

    public class Delegate : Object
    {
    }

    public class MulticastDelegate : Delegate
    {
    }

    /// <summary>Class rather than a C# delegate so ConvertDelegate's generic argument accepts it.</summary>
    public class Func<T, TResult> : MulticastDelegate
    {
        public TResult Invoke(T arg)
        {
            return default;
        }
    }

    /// <summary>Class like Func: the real type is an interop wrapper with op_Implicit(System.Action).</summary>
    public class Action : MulticastDelegate
    {
        public void Invoke()
        {
        }

        public static implicit operator Action(System.Action action)
        {
            return null;
        }
    }

    public class Action<T> : MulticastDelegate
    {
        public void Invoke(T arg)
        {
        }

        public static implicit operator Action<T>(System.Action<T> action)
        {
            return null;
        }
    }

    /// <summary>Boxed value type in the interop assembly; HasValue/Value are the real property names.</summary>
    public class Nullable<T> : Object
    {
        public bool HasValue
        {
            get { return false; }
        }

        public T Value
        {
            get { return default; }
        }

        public T GetValueOrDefault()
        {
            return default;
        }
    }
}

namespace Il2CppSystem.Threading
{
    /// <summary>Boxed value type in the interop assembly; only the name is needed to bind signatures.</summary>
    public class CancellationToken : Object
    {
    }
}

namespace Il2CppSystem.Threading.Tasks
{
    public class Task : Object
    {
        public bool IsCompleted
        {
            get { return false; }
        }
    }

    public class Task<TResult> : Task
    {
        public TResult Result
        {
            get { return default; }
        }
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public class Dictionary<TKey, TValue> : Il2CppSystem.Object
    {
        public TValue this[TKey key]
        {
            get { return default; }
        }

        public int Count
        {
            get { return 0; }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            value = default;
            return false;
        }
    }

    /// <summary>Implements the managed interface in the real assembly, so foreach binds to it.</summary>
    public interface IEnumerable<T> : System.Collections.Generic.IEnumerable<T>
    {
    }
}
