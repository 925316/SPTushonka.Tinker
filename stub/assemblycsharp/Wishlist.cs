using Il2CppInterop.Runtime.InteropTypes;

namespace EFT
{
    /// <summary>Values are baked into call sites.</summary>
    public enum EWishlistGroup
    {
        Quests = 0,
        Hideout = 1,
        Trading = 2,
        Equipment = 3,
        Other = 4,
    }

    public partial class WishlistManager : Il2CppObjectBase
    {
        public bool IsInWishlist(EFT.MongoID templateId, bool noError, out EWishlistGroup group)
        {
            group = default;
            return false;
        }
    }
}

