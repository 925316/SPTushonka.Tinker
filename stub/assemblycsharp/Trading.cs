using Il2CppInterop.Runtime.InteropTypes;

namespace EFT.InventoryLogic
{
    /// <summary>Values are baked into call sites.</summary>
    public enum EItemViewType
    {
        Empty = 1,
        Handbook = 2,
        Inventory = 3,
        ScavInventory = 4,
        TradingPlayer = 5,
        TradingTrader = 6,
        TradingSell = 7,
        TransferPlayer = 8,
        TransferTrader = 9,
        Ragfair = 10,
        WeaponModdingSimple = 11,
        NewOffer = 12,
        Insurance = 13,
        Hideout = 14,
        Quest = 15,
        Captcha = 16,
        Drag = 17,
        WeaponModdingInteractable = 18,
        Dropdown = 19,
        HideoutAreaStash = 20,
        EquipmentBuild = 21,
        Search = 22,
        SearchMinimal = 23,
        TransferToHideoutAreaStash = 24,
        OtherPlayerProfile = 25,
        OtherPlayerProfileSimple = 26,
        InventoryWithoutDiscard = 27,
        InventoryDuringMatching = 28,
    }

    /// <summary>Values are baked into call sites.</summary>
    public enum EItemPinLockState
    {
        Free = 0,
        Pinned = 1,
        Locked = 2,
    }

    /// <summary>Values are baked into call sites.</summary>
    public enum ECurrencyType
    {
        RUB = 0,
        USD = 1,
        EUR = 2,
        GP = 3,
    }

    public partial class ItemAddress : Il2CppObjectBase
    {
        public IContainer Container { get; set; }
    }

    public partial interface IContainer
    {
        Item ParentItem { get; }
    }

    public partial class Item : Il2CppObjectBase
    {
        public string Id { get; set; }

        public EFT.MongoID TemplateId { get; set; }

        public string StringTemplateId { get; }

        public ItemTemplate Template { get; }

        public int StackObjectsCount { get; set; }

        public float Weight { get; }

        public EItemPinLockState PinLockState { get; set; }

        public bool CanSellOnRagfair { get; }

        public ItemAddress Parent { get; }

        public string Name { get; }

        public string ShortName { get; }

        public bool QuestItem { get; }
    }

    /// <summary>Item template; the *LocalizationKey members are locale keys resolved via Localized().</summary>
    public partial class ItemTemplate : Il2CppObjectBase
    {
        public string Name { get; }

        public string ShortName { get; }

        public string NameLocalizationKey { get; }

        public string ShortNameLocalizationKey { get; }

        public string StringId { get; }

        public EFT.MongoID _id { get; }

        public ItemTemplate Parent { get; }
    }

    public partial class CompoundItem : Item
    {
    }

    /// <summary>Worn gear root: everything the player has equipped hangs below it.</summary>
    public partial class InventoryEquipment : CompoundItem
    {
    }

    public partial class ItemContext : Il2CppObjectBase
    {
        public Item Item { get; set; }

        public EItemViewType ViewType { get; set; }
    }

    public partial class CurrencyUtil
    {
        public static EFT.MongoID GetCurrencyId(ECurrencyType currencyType)
        {
            return null!;
        }
    }
}

namespace EFT
{
    public partial class SupplyData : Il2CppObjectBase
    {
        public Il2CppSystem.Collections.Generic.Dictionary<string, double> CurrencyCourses { get; set; }
    }

    public partial class InGameStatus
    {
        public static bool InRaid { get; set; }
    }

    public partial class BarterTemplate : Il2CppObjectBase
    {
        public string _tpl { get; set; }

        public double count { get; set; }

        public bool onlyFunctional { get; set; }
    }

    /// <summary>Implements ITradingSession in the real assembly, so Traders/ConfirmSell bind through it.</summary>
    public partial interface IEftSession : EFT.Trading.ITradingSession
    {
        EFT.UI.Ragfair.RagFair RagFair { get; }

        /// <summary>Whole flea price table keyed by template id, served by /client/items/prices.</summary>
        void RagfairGetPrices(
            Comfort.Common.Callback<Il2CppSystem.Collections.Generic.Dictionary<string, float>> callback
        );
    }

    /// <summary>Nested owner: the real TraderSettings type name is EFT.GlobalConfiguration+TraderSettings.</summary>
    public partial class GlobalConfiguration
    {
        public partial class TraderSettings
        {
            public bool AvailableInRaid { get; set; }

            public EFT.InventoryLogic.ECurrencyType Currency { get; set; }
        }
    }
}

namespace EFT.Trading
{
    public partial class TradingItemReference : Il2CppObjectBase
    {
        public EFT.InventoryLogic.Item Item { get; set; }

        public int Count { get; set; }
    }

    public partial interface ITradingSession
    {
        Il2CppSystem.Collections.Generic.IEnumerable<Trader> Traders { get; }

        void ConfirmSell(
            string traderId,
            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<TradingItemReference> items,
            int price,
            Comfort.Common.Callback onFinished
        );
    }

    public partial class Trader : Il2CppObjectBase
    {
        public partial class ItemPrice : Il2CppObjectBase
        {
            public int Amount { get; set; }
        }

        public string Id { get; }

        public string LocalizedName { get; }

        public EFT.GlobalConfiguration.TraderSettings Settings { get; }

        public EFT.SupplyData _supplyData { get; }

        public ITradingSession _trading { get; }

        public Il2CppSystem.Nullable<ItemPrice> GetUserItemPrice(EFT.InventoryLogic.Item item)
        {
            return null!;
        }

        public Il2CppSystem.Threading.Tasks.Task<Comfort.Common.IResult> RefreshAssortment(
            bool createIfNotExists,
            bool ignoreTimeout
        )
        {
            return null!;
        }
    }
}

namespace EFT.UI.Ragfair
{
    public partial class ItemMarketPrices : Il2CppObjectBase
    {
        public float avg { get; set; }
    }

    public partial class RagFair : Il2CppObjectBase
    {
        public bool Available { get; }

        public bool Disabled { get; }

        public bool CanBeSelectedAtRagfair(
            EFT.InventoryLogic.Item item,
            EFT.InventoryLogic.ItemController itemController,
            out string error
        )
        {
            error = string.Empty;
            return false;
        }

        public void GetMarketPrices(string templateId, Il2CppSystem.Action<ItemMarketPrices> prices)
        {
        }

        public void AddOffer(
            bool sellInOnePiece,
            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray items,
            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.BarterTemplate> requirements,
            Il2CppSystem.Action callback
        )
        {
        }
    }
}

namespace EFT.Communications
{
    /// <summary>Values are baked into call sites.</summary>
    public enum ENotificationDurationType
    {
        Default = 0,
        Long = 1,
        Infinite = 2,
        Custom = 3,
    }

    /// <summary>Values are baked into call sites.</summary>
    public enum ENotificationIconType
    {
        Default = 0,
        Alert = 1,
        Friend = 2,
        Mail = 3,
        Note = 4,
        Quest = 5,
        Achievement = 6,
        EntryPoint = 7,
        RagFair = 8,
        Hideout = 9,
    }

    public partial class NotificationManager
    {
        public static void DisplayMessageNotification(
            string message,
            ENotificationDurationType duration = ENotificationDurationType.Default,
            ENotificationIconType iconType = ENotificationIconType.Default,
            Il2CppSystem.Nullable<UnityEngine.Color> textColor = null!,
            bool rawText = true
        )
        {
        }
    }
}

