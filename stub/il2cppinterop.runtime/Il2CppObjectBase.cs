using System;

namespace Il2CppInterop.Runtime
{
    /// <summary>Turns a managed delegate into the il2cpp wrapper the game stores.</summary>
    public static partial class DelegateSupport
    {
        public static TIl2Cpp ConvertDelegate<TIl2Cpp>(Delegate @delegate)
        {
            return default!;
        }
    }

    public static partial class Il2CppType
    {
        public static Il2CppSystem.Type Of<T>()
        {
            return null!;
        }
    }
}

namespace Il2CppInterop.Runtime.InteropTypes
{
    public partial class Il2CppObjectBase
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
    public partial class Il2CppArrayBase<T>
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

    /// <summary>The ctor taking T[] is the one to use for method arguments.</summary>
    public partial class Il2CppReferenceArray<T> : Il2CppArrayBase<T>
    {
        public Il2CppReferenceArray(T[] array)
        {
        }
    }

    /// <summary>Marshals a value-type array (e.g. Color32[]) for il2cpp interop arguments.</summary>
    public partial class Il2CppStructArray<T> : Il2CppArrayBase<T>
    {
        public Il2CppStructArray(T[] array)
        {
        }

        public Il2CppStructArray(long length)
        {
        }

        public static implicit operator Il2CppStructArray<T>(T[] array)
        {
            return null!;
        }
    }

    public partial class Il2CppStringArray : Il2CppArrayBase<string>
    {
        public Il2CppStringArray(string[] array)
        {
        }
    }
}

namespace Il2CppInterop.Runtime.Injection
{
    /// <summary>Registers a managed class (e.g. a MonoBehaviour) so il2cpp can instantiate it.</summary>
    public static partial class ClassInjector
    {
        public static void RegisterTypeInIl2Cpp<T>()
            where T : class
        {
        }

        public static void RegisterTypeInIl2Cpp<T>(RegisterTypeOptions options)
            where T : class
        {
        }

        public static void RegisterTypeInIl2Cpp(System.Type type)
        {
        }
    }

    public partial class RegisterTypeOptions
    {
        public bool LogSuccess { get; set; }
    }
}

