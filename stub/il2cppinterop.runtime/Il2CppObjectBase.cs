using System;

namespace Il2CppInterop.Runtime
{
    /// <summary>Turns a managed delegate into the il2cpp wrapper the game stores.</summary>
    public static class DelegateSupport
    {
        public static TIl2Cpp ConvertDelegate<TIl2Cpp>(Delegate @delegate)
        {
            return default!;
        }
    }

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

        /// <summary>Resolved by il2cpp, so neither `as` nor `is` works here.</summary>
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
