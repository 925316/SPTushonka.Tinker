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
}
