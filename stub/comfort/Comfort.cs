namespace Comfort.Common
{
    public interface IResult
    {
        string Error { get; }

        bool Failed { get; }

        bool Succeed { get; }
    }

    /// <summary>Wrapper delegate: converts from System.Action&lt;IResult&gt; in the real assembly.</summary>
    public class Callback : Il2CppSystem.MulticastDelegate
    {
        public void Invoke(IResult result)
        {
        }

        public static implicit operator Callback(System.Action<IResult> action)
        {
            return null;
        }
    }

    /// <summary>Boxed value type in the interop assembly; Value and Succeed are the real names.</summary>
    public class Result<T> : Il2CppSystem.Object
    {
        public T Value { get; set; }

        public string Error { get; set; }

        public bool Succeed { get; }
    }

    /// <summary>Same wrapper shape as <see cref="Callback"/>; the real one converts from Action&lt;Result&lt;T&gt;&gt;.</summary>
    public class Callback<T> : Il2CppSystem.MulticastDelegate
    {
        public void Invoke(Result<T> result)
        {
        }

        public static implicit operator Callback<T>(System.Action<Result<T>> action)
        {
            return null;
        }
    }
}
