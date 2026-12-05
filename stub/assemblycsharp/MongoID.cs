namespace EFT;

/// <summary>
/// Shape of EFT.MongoID. IL2CPP's interop generator emits value types as classes deriving
/// from Il2CppSystem.ValueType, so the IL signature is `class EFT.MongoID`, not
/// `valuetype EFT.MongoID`. Declaring this as a struct makes the compiler emit a
/// `valuetype` return/parameter and the JIT then fails with
/// "Method not found: 'EFT.MongoID EFT.Quests.Condition.get_id()'".
/// </summary>
public class MongoID
{
    /// <summary>Lets `string id = condition.id;` bind to MongoID.op_Implicit.</summary>
    public static implicit operator string(MongoID value)
    {
        return string.Empty;
    }

    /// <summary>Lets `(MongoID)condition.target;` bind to MongoID.op_Implicit.</summary>
    public static implicit operator MongoID(string value)
    {
        return null;
    }

    public override string ToString()
    {
        return string.Empty;
    }
}
