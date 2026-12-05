namespace EFT;

/// <summary>Progress of some conditions lives here, keyed by the condition target.</summary>
public class Profile
{
    public ProfileVariablesStorage ProfileVariables { get; set; } = new();
}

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
