using System;

namespace Il2CppInterop.Runtime
{
    /// <summary>
    /// Shape of Il2CppInterop.Runtime.DelegateSupport. <see cref="ConvertDelegate{TIl2Cpp}"/>
    /// turns a managed delegate into the il2cpp delegate wrapper, which is how
    /// <c>ConditionProgressChecker.SetCurrentValueGetter</c> receives a lambda.
    /// The real method constrains TIl2Cpp to Il2CppObjectBase; the stub does not, so that
    /// Il2CppSystem.Func can stay free of a back-reference to this assembly. Constraints are
    /// a compile-time check only and are re-evaluated by the JIT against the real types.
    /// </summary>
    public static class DelegateSupport
    {
        public static TIl2Cpp ConvertDelegate<TIl2Cpp>(Delegate @delegate)
        {
            return default!;
        }
    }

    /// <summary>
    /// Shape of Il2CppInterop.Runtime.Il2CppType, the source of the type tokens passed to
    /// <c>new GameObject(name, Type[])</c>.
    /// </summary>
    public static class Il2CppType
    {
        public static Il2CppSystem.Type Of<T>()
        {
            return null!;
        }
    }
}

namespace Il2CppInterop.Runtime.InteropTypes
{
    /// <summary>
    /// Shape of Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase, the root of every
    /// generated interop type. References to it appear in signatures and in null checks,
    /// which is why the manually defined operator is declared too.
    /// </summary>
    public class Il2CppObjectBase
    {
        public IntPtr Pointer { get; }

        protected Il2CppObjectBase()
        {
        }

        public Il2CppObjectBase(IntPtr pointer)
        {
            Pointer = pointer;
        }

        /// <summary>
        /// Checks the il2cpp runtime type and returns a wrapper of the requested type, or
        /// null. A plain <c>as</c>/<c>is</c> cannot be used: it tests the managed wrapper
        /// type, while the real conversion is resolved by il2cpp.
        /// </summary>
        public T TryCast<T>() where T : Il2CppObjectBase
        {
            return null!;
        }

        public static bool operator ==(Il2CppObjectBase left, Il2CppObjectBase right)
        {
            return ReferenceEquals(left, right);
        }

        public static bool operator !=(Il2CppObjectBase left, Il2CppObjectBase right)
        {
            return !ReferenceEquals(left, right);
        }

        public override bool Equals(object obj)
        {
            return ReferenceEquals(this, obj);
        }

        public override int GetHashCode()
        {
            return Pointer.GetHashCode();
        }

        public override string ToString()
        {
            return Pointer.ToString();
        }
    }
}

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    /// <summary>
    /// Shape of Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase&lt;T&gt;, limited
    /// to <see cref="Length"/> and the indexer, which is all the button search needs.
    /// The real type lives in Il2CppInterop.Runtime.InteropTypes.Arrays, so the namespace
    /// has to match exactly or the call site would reference a type that does not exist.
    /// </summary>
    public class Il2CppArrayBase<T>
    {
        public int Length
        {
            get { return 0; }
        }

        public T this[int index]
        {
            get { return default!; }
        }
    }
}
