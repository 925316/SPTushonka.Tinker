using Il2CppInterop.Runtime.InteropTypes;

namespace EFT.Quests
{
    /// <summary>
    /// How a condition's current value is compared against <see cref="Condition.value"/>.
    /// The numeric values are baked into call sites, so they must match the real enum.
    /// </summary>
    public enum ECompareMethod
    {
        MoreOrEqual = 0,
        Equal = 1,
        NotEqual = 2,
        More = 3,
        Less = 4,
        LessOrEqual = 5,
    }

    /// <summary>
    /// Shape of EFT.Quests.Condition. Derives from Il2CppObjectBase in the real assembly
    /// (via Il2CppSystem.Object), which is what makes <c>TryCast</c> available.
    /// </summary>
    public class Condition : Il2CppObjectBase
    {
        public EFT.MongoID id { get; set; }

        public float value { get; set; }

        public ECompareMethod compareMethod { get; set; }
    }

    /// <summary>Shape of EFT.Quests.ConditionOneTarget, the base of single-target conditions.</summary>
    public class ConditionOneTarget : Condition
    {
        public string target { get; set; }
    }

    /// <summary>
    /// Shape of EFT.Quests.ConditionProgressChecker. The value getter is what the game
    /// polls to decide whether the condition is fulfilled.
    /// </summary>
    public class ConditionProgressChecker : Il2CppObjectBase
    {
        public double CurrentValue { get; }

        public void SetCurrentValueGetter(Il2CppSystem.Func<ConditionProgressChecker, double> getter)
        {
        }
    }

    /// <summary>
    /// Shape of EFT.Quests.Conditional&lt;T&gt;. <see cref="Id"/>,
    /// <see cref="IsConditionDone"/> and <see cref="ProgressCheckers"/> live here, not on
    /// the derived quest type.
    /// </summary>
    public class Conditional<T> where T : Conditional<T>
    {
        public string Id { get; set; }

        public bool IsConditionDone(Condition condition)
        {
            return false;
        }

        public Il2CppSystem.Collections.Generic.Dictionary<Condition, ConditionProgressChecker> ProgressCheckers { get; set; }
    }

    /// <summary>Shape of EFT.Quests.ConditionalController&lt;T&gt;.</summary>
    public class ConditionalController<T>
    {
        public ConditionsConnectorsManager<T> ConditionsConnectorsManager { get; set; }
    }

    /// <summary>
    /// Shape of EFT.Quests.ConditionsConnectorsManager&lt;T&gt;. The real type is abstract
    /// and the property returns it with a virtual dispatch, so only the signature matters.
    /// </summary>
    public class ConditionsConnectorsManager<T>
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

    /// <summary>Shape of EFT.Quests.Quest.</summary>
    public class Quest : Conditional<Quest>
    {
    }

    /// <summary>
    /// Shape of EFT.Quests.QuestController. The four calls below are the whole skip path:
    /// CompleteConditionById / CompleteConditionGeneric handle the bookkeeping, the
    /// conditions manager drives the state machine, and the profile variables cover
    /// single-target conditions such as "visit place".
    /// </summary>
    public class QuestController : ConditionalController<Quest>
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
    /// <summary>Shape of EFT.InventoryLogic.ItemController. Only its existence matters here.</summary>
    public class ItemController
    {
    }
}
