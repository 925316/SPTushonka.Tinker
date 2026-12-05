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
    }
}
