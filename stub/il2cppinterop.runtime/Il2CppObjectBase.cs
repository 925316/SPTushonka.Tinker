using System;

namespace Il2CppInterop.Runtime.InteropTypes;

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
