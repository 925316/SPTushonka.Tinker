namespace Il2CppSystem
{
    /// <summary>No Il2CppObjectBase base: referencing that assembly here would be a build cycle.</summary>
    public partial class Object
    {
    }

    public partial class Type : Object
    {
    }

    public partial class Delegate : Object
    {
    }

    public partial class MulticastDelegate : Delegate
    {
    }

    /// <summary>Class rather than a C# delegate so ConvertDelegate's generic argument accepts it.</summary>
    public partial class Func<T, TResult> : MulticastDelegate
    {
        public TResult Invoke(T arg)
        {
            return default;
        }
    }

    /// <summary>Class like Func: the real type is an interop wrapper with op_Implicit(System.Action).</summary>
    public partial class Action : MulticastDelegate
    {
        public void Invoke()
        {
        }

        public static implicit operator Action(System.Action action)
        {
            return null;
        }
    }

    public partial class Action<T> : MulticastDelegate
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
    public partial class Nullable<T> : Object
    {
        public bool HasValue
        {
            get { return false; }
        }

        public T Value
        {
            get { return default; }
        }
    }
}

namespace Il2CppSystem.Threading
{
    /// <summary>Boxed value type in the interop assembly; only the name is needed to bind signatures.</summary>
    public partial class CancellationToken : Object
    {
    }
}

namespace Il2CppSystem.Threading.Tasks
{
    public partial class Task : Object
    {
    }

    public partial class Task<TResult> : Task
    {
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public partial class Dictionary<TKey, TValue> : Il2CppSystem.Object
    {
        public TValue this[TKey key]
        {
            get { return default; }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            value = default;
            return false;
        }
    }

    public partial class List<T> : Il2CppSystem.Object
    {
        public int Count
        {
            get { return 0; }
        }

        public T this[int index]
        {
            get { return default!; }
        }

        public void Add(T item)
        {
        }
    }

    public partial class HashSet<T> : Il2CppSystem.Object
    {
        public int Count
        {
            get { return 0; }
        }

        public bool Contains(T item)
        {
            return false;
        }

        public void Add(T item)
        {
        }
    }

    /// <summary>Implements the managed interface in the real assembly, so foreach binds to it.</summary>
    public partial interface IEnumerable<T> : System.Collections.Generic.IEnumerable<T>
    {
    }
}

