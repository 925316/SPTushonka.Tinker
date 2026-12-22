using Il2CppInterop.Runtime.InteropTypes;

namespace EFT.Quests
{
    /// <summary>Values are baked into call sites.</summary>
    public enum ECompareMethod
    {
        MoreOrEqual = 0,
        Equal = 1,
        NotEqual = 2,
        More = 3,
        Less = 4,
        LessOrEqual = 5,
    }

    /// <summary>Values are baked into call sites.</summary>
    public enum EQuestStatus
    {
        Locked = 0,
        AvailableForStart = 1,
        Started = 2,
        AvailableForFinish = 3,
        Success = 4,
        Fail = 5,
        FailRestartable = 6,
        MarkedAsFailed = 7,
        Expired = 8,
        AvailableAfter = 9,
        AutoStart = 10,
    }

    public partial class Condition : Il2CppObjectBase
    {
        public EFT.MongoID id { get; set; }

        public float value { get; set; }

        public ECompareMethod compareMethod { get; set; }
    }

    public partial class ConditionOneTarget : Condition
    {
        public string target { get; set; }
    }

    public partial class ConditionProgressChecker : Il2CppObjectBase
    {
        public double CurrentValue { get; }

        public void SetCurrentValueGetter(Il2CppSystem.Func<ConditionProgressChecker, double> getter)
        {
        }

        public bool Test()
        {
            return false;
        }
    }

    public partial class Conditional<T> where T : Conditional<T>
    {
        public string Id { get; set; }

        public EQuestStatus QuestStatus { get; set; }

        public bool IsConditionDone(Condition condition)
        {
            return false;
        }

        public void CheckForStatusChange(bool fromServer, bool canFail, bool notify)
        {
        }

        public Il2CppSystem.Collections.Generic.Dictionary<Condition, ConditionProgressChecker> ProgressCheckers { get; set; }
    }

    public partial class ConditionalController<T>
    {
        public ConditionsConnectorsManager<T> ConditionsConnectorsManager { get; set; }
    }

    /// <summary>Abstract in the real assembly; the property returns the concrete override.</summary>
    public partial class ConditionsConnectorsManager<T>
    {
        public void SetConditionCurrentValue(
            EFT.Profile profile,
            T conditional,
            Condition condition,
            double value,
            bool notify)
        {
        }
    }

    public partial class Quest : Conditional<Quest>
    {
    }

    public partial class QuestController : ConditionalController<Quest>
    {
        public void CompleteConditionGeneric(Quest quest, Condition condition)
        {
        }

        public void CompleteConditionById(string questTemplateId, string conditionId)
        {
        }
    }
}

namespace EFT.InventoryLogic
{
    public partial class ItemController : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        public EFT.InventoryLogic.Item RootItem { get; }
    }
}

