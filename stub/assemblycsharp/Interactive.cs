using Il2CppInterop.Runtime.InteropTypes;

/// <summary>Marker implemented (through InteractableObject) by everything the world keeps in LootList.</summary>
public partial interface IKillable
{
}

namespace EFT
{
    public partial class GameWorld : UnityEngine.MonoBehaviour
    {
        /// <summary>Loose loot and corpses; entries are filtered to LootItem and corpses skipped.</summary>
        public Il2CppSystem.Collections.Generic.List<IKillable> LootList { get; }

        public EFT.Player MainPlayer { get; }

        public CommonAssets.Scripts.Game.ExfiltrationController ExfiltrationController { get; }
    }

    public partial class Player : UnityEngine.MonoBehaviour
    {
        public Player()
        {
        }

        public UnityEngine.Vector3 Position { get; }

        public EFT.Profile Profile { get; }
    }
}

namespace EFT.Interactive
{
    public partial class InteractableObject : UnityEngine.MonoBehaviour, IKillable
    {
    }

    /// <summary>Loose loot on the ground; ObservedLootItem is the live client subclass.</summary>
    public partial class LootItem : InteractableObject
    {
        public EFT.InventoryLogic.Item Item { get; }

        public string Name { get; }
    }

    /// <summary>Corpse container; also a LootItem, so the loot scan skips it explicitly.</summary>
    public partial class Corpse : LootItem
    {
    }

    /// <summary>Live client subclass component found on loose world loot.</summary>
    public partial class ObservedLootItem : LootItem
    {
    }

    /// <summary>Base of world interactive objects (containers, doors, ...).</summary>
    public partial class WorldInteractiveObject : UnityEngine.MonoBehaviour
    {
    }

    /// <summary>A lootable container (duffle bag, jacket, safe...): physical, but not a LootItem.</summary>
    public partial class LootableContainer : WorldInteractiveObject
    {
        public EFT.InventoryLogic.ItemController ItemOwner { get; }

        public string Template { get; }
    }

    /// <summary>Values are baked into call sites; keep them identical to the real enum.</summary>
    public enum EExfiltrationStatus
    {
        NotPresent = 1,
        UncompleteRequirements = 2,
        Countdown = 3,
        RegularMode = 4,
        Pending = 5,
        AwaitsManualActivation = 6,
        Hidden = 7,
    }

    public partial class ExitTriggerSettings
    {
        public string Name { get; }
    }

    public partial class ExfiltrationPoint : UnityEngine.MonoBehaviour
    {
        public ExitTriggerSettings Settings { get; }

        public EExfiltrationStatus Status { get; }
    }
}

namespace CommonAssets.Scripts.Game
{
    public partial class ExfiltrationController
    {
        public static ExfiltrationController Instance { get; }

        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.Interactive.ExfiltrationPoint> ExfiltrationPoints { get; }
    }
}

