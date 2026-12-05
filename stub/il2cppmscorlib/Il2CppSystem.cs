namespace Il2CppSystem
{
    /// <summary>
    /// Shape of Il2CppSystem.Object. Declared without Il2CppObjectBase as its base, see the
    /// project file: referencing Il2CppInterop.Runtime from here would be a build cycle.
    /// Only signatures depend on it, so the missing base never reaches the JIT.
    /// </summary>
    public class Object
    {
    }

    /// <summary>Shape of Il2CppSystem.Type, needed by Il2CppType.Of&lt;T&gt; and GameObject.</summary>
    public class Type : Object
    {
    }

    /// <summary>Shape of Il2CppSystem.Delegate.</summary>
    public class Delegate : Object
    {
    }

    /// <summary>Shape of Il2CppSystem.MulticastDelegate.</summary>
    public class MulticastDelegate : Delegate
    {
    }

    /// <summary>
    /// Shape of Il2CppSystem.Func&lt;T, TResult&gt;, which is what
    /// ConditionProgressChecker.SetCurrentValueGetter receives. Built with a plain managed
    /// delegate plus DelegateSupport.ConvertDelegate.
    /// </summary>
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
    /// <summary>
    /// Shape of Il2CppSystem.Collections.Generic.Dictionary&lt;TKey, TValue&gt;, limited to
    /// the indexer. The real indexer throws when the key is missing, so callers must guard.
    /// </summary>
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
