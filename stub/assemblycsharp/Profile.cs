namespace EFT;

/// <summary>Progress of some conditions lives here, keyed by the condition target.</summary>
public partial class Profile
{
    public ProfileVariablesStorage ProfileVariables { get; set; } = new();

    /// <summary>Owns the player's wishlist; used to highlight wishlisted loot in the ESP.</summary>
    public WishlistManager WishlistManager { get; set; }
}

public partial class ProfileVariablesStorage
{
    public void SetVariableValue(EFT.MongoID variableId, int value)
    {
    }
}

