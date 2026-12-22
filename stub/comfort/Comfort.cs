namespace Comfort.Common
{
    public partial interface IResult
    {
        string Error { get; }

        bool Succeed { get; }
    }

    /// <summary>Wrapper delegate: converts from System.Action&lt;IResult&gt; in the real assembly.</summary>
    public partial class Callback : Il2CppSystem.MulticastDelegate
    {
        public static implicit operator Callback(System.Action<IResult> action)
        {
            return null;
        }
    }

    /// <summary>Boxed value type in the interop assembly; Value and Succeed are the real names.</summary>
    public partial class Result<T> : Il2CppSystem.Object
    {
        public T Value { get; set; }

        public bool Succeed { get; }
    }

    /// <summary>Same wrapper shape as <see cref="Callback"/>; the real one converts from Action&lt;Result&lt;T&gt;&gt;.</summary>
    public partial class Callback<T> : Il2CppSystem.MulticastDelegate
    {
        public static implicit operator Callback<T>(System.Action<Result<T>> action)
        {
            return null;
        }
    }

    /// <summary>Game-wide singleton registry; GameWorld is reached through Singleton&lt;GameWorld&gt;.Instance.</summary>
    public partial class Singleton<T>
        where T : class
    {
        public static T Instance
        {
            get { return null!; }
        }

        public static bool Instantiated
        {
            get { return false; }
        }

        public static void Create(T instance)
        {
        }

        public static void Release()
        {
        }

        public static bool TryRelease()
        {
            return false;
        }
    }
}

