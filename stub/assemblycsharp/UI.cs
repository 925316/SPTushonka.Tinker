using System;

namespace EFT.UI;

/// <summary>
/// Profile lives on this base, not on QuestObjectiveView; moving it down would make the JIT
/// look for a method the real base does not have.
/// </summary>
public class ObjectiveView<TObjectiveView> : UnityEngine.MonoBehaviour
    where TObjectiveView : ObjectiveView<TObjectiveView>
{
    public EFT.Profile Profile { get; set; }
}

public class QuestObjectiveView : ObjectiveView<QuestObjectiveView>
{
    public DefaultUIButton _handoverButton { get; set; }

    public EFT.Quests.QuestController _questController { get; set; }

    public EFT.InventoryLogic.ItemController _itemController { get; set; }

    public void Show(
        EFT.Quests.Quest quest,
        EFT.Quests.Condition condition,
        EFT.Quests.QuestController questController,
        EFT.InventoryLogic.ItemController itemController,
        UnityEngine.Sprite icon,
        bool childCondition,
        string prefix)
    {
    }
}

public class DefaultUIButton : UnityEngine.MonoBehaviour
{
    public UnityEngine.UI.LayoutElement _layoutElement { get; set; }

    public UnityEngine.Events.UnityEvent OnClick { get; set; } = new();

    public void SetRawText(string text, int fontSize)
    {
    }
}

public class DialogWindowContext
{
}

/// <summary>One TextMeshPro label; Show writes it through SetText.</summary>
public class SimpleTooltip : UnityEngine.MonoBehaviour
{
    public Il2CppSystem.Threading.CancellationToken Show(
        string text,
        Il2CppSystem.Nullable<UnityEngine.Vector2> offset,
        float delay,
        Il2CppSystem.Nullable<float> maxWidth,
        bool locked)
    {
        return null!;
    }

    public void SetText(string text)
    {
    }
}

/// <summary>The item card; derives from SimpleTooltip, which is what the type check relies on.</summary>
public class ItemTooltip : SimpleTooltip
{
}

public class ItemUiContext
{
    public static ItemUiContext Instance { get; set; }

    public EFT.IEftSession Session { get; set; }

    public EFT.InventoryLogic.ItemContext CurrentItemContext { get; set; }

    public EFT.InventoryLogic.ItemController _itemController { get; set; }

    public void Update()
    {
    }

    /// <summary>Parameter names and optional defaults must match so named arguments bind.</summary>
    public DialogWindowContext ShowMessageWindow(
        string description,
        Action acceptAction,
        Action cancelAction = null,
        string caption = null,
        float time = 0f,
        bool forceShow = false,
        TMPro.TextAlignmentOptions alignment = TMPro.TextAlignmentOptions.Center,
        bool showCursor = false,
        bool exitActsAsAccept = false)
    {
        return new DialogWindowContext();
    }
}
