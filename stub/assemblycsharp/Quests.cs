namespace EFT.Quests
{
    /// <summary>
    /// Shape of EFT.Quests.Condition, a class in the real assembly. <see cref="id"/> is the
    /// only member QuestPass reads.
    /// </summary>
    public class Condition
    {
        public EFT.MongoID id { get; set; }
    }

    /// <summary>
    /// Shape of EFT.Quests.Conditional&lt;T&gt;. <see cref="Id"/> and
    /// <see cref="IsConditionDone"/> live here, not on the derived quest type.
    /// </summary>
    public class Conditional<T> where T : Conditional<T>
    {
        public string Id { get; set; }

        public bool IsConditionDone(Condition condition)
        {
            return false;
        }
    }

    /// <summary>Shape of EFT.Quests.Quest.</summary>
    public class Quest : Conditional<Quest>
    {
    }

    /// <summary>
    /// Shape of EFT.Quests.QuestController. <see cref="CompleteConditionGeneric"/> is what
    /// the SKIP button calls; the real implementation updates the local quest state.
    /// </summary>
    public class QuestController
    {
        public void CompleteConditionGeneric(Quest quest, Condition condition)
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
