namespace EFT;

/// <summary>
/// Must stay a class: interop emits the value type as `class EFT.MongoID`, and a struct
/// makes the emitted signature `valuetype`, which fails at JIT with Method not found.
/// </summary>
public partial class MongoID
{
    public static implicit operator string(MongoID value)
    {
        return string.Empty;
    }

    public static implicit operator MongoID(string value)
    {
        return null;
    }

    public override string ToString()
    {
        return string.Empty;
    }
}

