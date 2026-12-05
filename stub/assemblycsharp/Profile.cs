namespace EFT;

/// <summary>
/// Shape of EFT.Profile. Only the variables storage is needed: some conditions, such as
/// "visit place", are tracked there rather than in the progress checker.
/// </summary>
public class Profile
{
    public ProfileVariablesStorage ProfileVariables { get; set; } = new();
}

/// <summary>Shape of EFT.ProfileVariablesStorage.</summary>
public class ProfileVariablesStorage
{
    public void SetVariableValue(EFT.MongoID variableId, int value)
    {
    }

    public int GetVariableValue(EFT.MongoID variableId)
    {
        return 0;
    }
}
