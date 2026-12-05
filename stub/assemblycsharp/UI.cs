using System;

namespace EFT.UI;

/// <summary>
/// Shape of EFT.UI.QuestObjectiveView. The real type derives from a much longer chain
/// (UIElement -> Sirenix SerializedMonoBehaviour), which QuestPass never touches, so the
/// stub only needs the members it uses.
/// </summary>
public class QuestObjectiveView : UnityEngine.MonoBehaviour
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

/// <summary>Shape of EFT.UI.DefaultUIButton, the button prefab the SKIP button clones.</summary>
public class DefaultUIButton : UnityEngine.MonoBehaviour
{
    public UnityEngine.UI.LayoutElement _layoutElement { get; set; }

    public UnityEngine.Events.UnityEvent OnClick { get; set; } = new();

    public void SetRawText(string text, int fontSize)
    {
    }
}

/// <summary>Shape of EFT.UI.DialogWindowContext, the return value of the confirmation.</summary>
public class DialogWindowContext
{
}

/// <summary>
/// Shape of EFT.UI.ItemUiContext. Only the static <see cref="Instance"/> and the managed
/// <see cref="ShowMessageWindow(string, Action, Action, string, float, bool, TMPro.TextAlignmentOptions, bool, bool)"/>
/// overload are declared; the parameter names and optional defaults match the real
/// signature so named arguments work.
/// </summary>
public class ItemUiContext
{
    public static ItemUiContext Instance { get; set; }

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
