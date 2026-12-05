using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Events;

namespace QuestPass.Client;

internal static class QuestSkip
{
    internal const string ButtonName = "QuestPassSkipButton";

    private static ManualLogSource _log = null!;

    internal static ConfigEntry<bool>? Enabled { get; private set; }
    internal static ConfigEntry<bool>? AlwaysDisplay { get; private set; }

    internal static void Enable(Harmony harmony, ConfigFile config, ManualLogSource log)
    {
        _log = log;
        Enabled = config.Bind("QuestSkip", "Enabled", true, "Show a SKIP button on unfinished quest objectives.");
        AlwaysDisplay = config.Bind(
            "QuestSkip",
            "AlwaysDisplay",
            true,
            "Keep the SKIP button visible. When off the button is created but hidden, which is only useful as a base for a future hotkey."
        );

        harmony.PatchAll(typeof(QuestObjectiveViewPatch));
        log.LogInfo("QuestSkip: skip buttons on quest objectives");
    }

    internal static void Log(string message) => _log.LogInfo(message);
    internal static void LogError(string message) => _log.LogError(message);
    internal static void LogWarning(string message) => _log.LogWarning(message);

    internal static double CompletionValue(Condition condition)
    {
        double value = condition.value;
        switch (condition.compareMethod)
        {
            case ECompareMethod.More:
            case ECompareMethod.NotEqual:
                return value + 1d;
            case ECompareMethod.Less:
                return value - 1d;
            default:
                return value;
        }
    }
}

internal sealed class SkipHandle
{
    internal GameObject GameObject = null!;

    internal UnityEvent ClickEvent = null!;
}

[HarmonyPatch(typeof(QuestObjectiveView), nameof(QuestObjectiveView.Show))]
internal static class QuestObjectiveViewPatch
{
    [HarmonyPostfix]
    private static void Postfix(
        QuestObjectiveView __instance,
        Quest quest,
        Condition condition,
        QuestController questController
    )
    {
        if (QuestSkip.Enabled?.Value != true)
        {
            return;
        }

        if (__instance == null || quest == null || condition == null || questController == null)
        {
            return;
        }

        if (quest.IsConditionDone(condition))
        {
            return;
        }

        var profile = __instance.Profile;

        var handover = __instance._handoverButton;
        DefaultUIButton template;
        Transform parent;
        bool dockRight;

        if (handover != null && handover.transform != null)
        {
            template = handover;
            parent = handover.transform.parent;
            dockRight = false;
        }
        else
        {
            template = FindTemplateFrom(__instance.transform);
            parent = __instance.transform;
            dockRight = true;
        }

        if (parent == null || parent.Find(QuestSkip.ButtonName) != null)
        {
            return;
        }

        SkipHandle handle;
        try
        {
            handle = template != null ? CloneButton(template, parent) : CreateFallbackButton(parent);
        }
        catch (Exception ex)
        {
            QuestSkip.LogError($"QuestSkip: cannot create the button: {ex}");
            return;
        }

        if (handle == null || handle.GameObject == null || handle.ClickEvent == null)
        {
            return;
        }

        handle.GameObject.name = QuestSkip.ButtonName;
        if (dockRight && QuestSkip.AlwaysDisplay?.Value == true)
        {
            DockRight(handle.GameObject);
        }

        handle.ClickEvent.RemoveAllListeners();
        handle.ClickEvent.AddListener((UnityAction)(() => OnClick(handle, questController, profile, quest, condition)));
        handle.GameObject.SetActive(QuestSkip.AlwaysDisplay?.Value == true);
    }

    private static DefaultUIButton FindTemplateFrom(Transform from)
    {
        if (from == null)
        {
            return null!;
        }

        var direct = from.GetComponentInChildren<DefaultUIButton>(true);
        if (direct != null && direct.gameObject.name != QuestSkip.ButtonName)
        {
            return direct;
        }

        var root = from.root;
        if (root == null)
        {
            return null!;
        }

        var all = root.GetComponentsInChildren<DefaultUIButton>(true);
        if (all == null)
        {
            return null!;
        }

        for (int i = 0; i < all.Length; i++)
        {
            var candidate = all[i];
            if (candidate == null || candidate.gameObject.name == QuestPass.Client.QuestSkip.ButtonName)
            {
                continue;
            }

            return candidate;
        }

        return null!;
    }

    private static SkipHandle CloneButton(DefaultUIButton template, Transform parent)
    {
        var clone = UnityEngine.Object.Instantiate(template, parent);
        clone.SetRawText("SKIP", 22);
        if (clone._layoutElement != null)
        {
            clone._layoutElement.minWidth = 100f;
        }

        return new SkipHandle { GameObject = clone.gameObject, ClickEvent = clone.OnClick };
    }

    private static SkipHandle CreateFallbackButton(Transform parent)
    {
        var gameObject = new GameObject(
            QuestPass.Client.QuestSkip.ButtonName,
            new Il2CppSystem.Type[]
            {
                Il2CppType.Of<RectTransform>(),
                Il2CppType.Of<UnityEngine.UI.Image>(),
                Il2CppType.Of<UnityEngine.UI.Button>(),
                Il2CppType.Of<UnityEngine.UI.LayoutElement>(),
            }
        );
        gameObject.transform.SetParent(parent, false);

        var rect = gameObject.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(100f, 30f);
        }

        var image = gameObject.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            image.color = new Color(0.16f, 0.16f, 0.16f, 0.95f);
        }

        var button = gameObject.GetComponent<UnityEngine.UI.Button>();
        if (button == null)
        {
            throw new InvalidOperationException("the Button component was not created");
        }

        if (image != null)
        {
            button.targetGraphic = image;
        }

        var layout = gameObject.GetComponent<UnityEngine.UI.LayoutElement>();
        if (layout != null)
        {
            layout.minWidth = 100f;
            layout.preferredWidth = 100f;
            layout.minHeight = 30f;
            layout.preferredHeight = 30f;
        }

        var labelObject = new GameObject(
            "Label",
            new Il2CppSystem.Type[]
            {
                Il2CppType.Of<RectTransform>(),
                Il2CppType.Of<TMPro.TextMeshProUGUI>(),
            }
        );
        labelObject.transform.SetParent(gameObject.transform, false);

        var label = labelObject.GetComponent<TMPro.TextMeshProUGUI>();
        if (label != null)
        {
            label.text = "SKIP";
            label.fontSize = 22f;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.color = Color.white;

            var labelRect = labelObject.GetComponent<RectTransform>();
            if (labelRect != null)
            {
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
            }
        }

        return new SkipHandle { GameObject = gameObject, ClickEvent = button.onClick };
    }

    private static void DockRight(GameObject gameObject)
    {
        var rect = gameObject.GetComponent<RectTransform>();
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-8f, 0f);
    }

    private static void OnClick(
        SkipHandle handle,
        QuestController controller,
        EFT.Profile? profile,
        Quest quest,
        Condition condition
    )
    {
        if (quest.IsConditionDone(condition))
        {
            handle.GameObject.SetActive(false);
            return;
        }

        try
        {
            ItemUiContext.Instance.ShowMessageWindow(
                description: "Skip this objective?",
                acceptAction: () => Complete(handle, controller, profile, quest, condition),
                cancelAction: () => { },
                caption: "QuestPass"
            );
        }
        catch (Exception ex)
        {
            QuestPass.Client.QuestSkip.LogError($"QuestSkip: cannot open the confirmation: {ex}");
        }
    }

    private static void Complete(
        SkipHandle handle,
        QuestController controller,
        EFT.Profile? profile,
        Quest quest,
        Condition condition
    )
    {
        string conditionId = condition.id;

        try
        {
            controller.CompleteConditionById(quest.Id, conditionId);
        }
        catch (Exception ex)
        {
            QuestPass.Client.QuestSkip.LogError($"QuestSkip: CompleteConditionById failed for {conditionId}: {ex}");
        }

        try
        {
            controller.CompleteConditionGeneric(quest, condition);
        }
        catch (Exception ex)
        {
            QuestPass.Client.QuestSkip.LogError($"QuestSkip: CompleteConditionGeneric failed for {conditionId}: {ex}");
        }

        double target = QuestPass.Client.QuestSkip.CompletionValue(condition);

        if (profile == null)
        {
            QuestPass.Client.QuestSkip.LogWarning($"QuestSkip: no profile, cannot drive the conditions manager for {conditionId}");
        }
        else
        {
            ApplyChecker(controller, profile, quest, condition, target, true);

            try
            {
                // Some conditions keep their progress in the profile variables, keyed by target.
                var oneTarget = condition.TryCast<ConditionOneTarget>();
                if (oneTarget != null && !string.IsNullOrEmpty(oneTarget.target))
                {
                    var variables = profile.ProfileVariables;
                    if (variables != null)
                    {
                        variables.SetVariableValue((EFT.MongoID)oneTarget.target, (int)target);
                    }
                }
            }
            catch (Exception ex)
            {
                QuestPass.Client.QuestSkip.LogError($"QuestSkip: profile variable failed for {conditionId}: {ex}");
            }
        }

        if (!quest.IsConditionDone(condition) && profile != null)
        {
            // The checker caches its last result, so it needs a second evaluation to see the getter.
            ApplyChecker(controller, profile, quest, condition, target, false);
        }

        if (quest.IsConditionDone(condition))
        {
            handle.GameObject.SetActive(false);
            var status = RefreshQuestStatus(quest);
            QuestPass.Client.QuestSkip.Log(
                $"QuestSkip: completed condition {conditionId} of quest {quest.Id} (status={status})"
            );
            return;
        }

        QuestPass.Client.QuestSkip.LogWarning(
            $"QuestSkip: condition {conditionId} of quest {quest.Id} did not complete "
                + $"(checker={DescribeChecker(quest, condition)})"
        );
    }

    private static void ApplyChecker(
        QuestController controller,
        EFT.Profile profile,
        Quest quest,
        Condition condition,
        double target,
        bool notify
    )
    {
        try
        {
            var checker = TryGetChecker(quest, condition);
            if (checker != null)
            {
                double captured = target;
                checker.SetCurrentValueGetter(
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Func<ConditionProgressChecker, double>>(
                        new System.Func<ConditionProgressChecker, double>(_ => captured)
                    )
                );
            }

            var manager = controller.ConditionsConnectorsManager;
            if (manager != null)
            {
                manager.SetConditionCurrentValue(profile, quest, condition, target, notify);
            }

            if (checker != null)
            {
                checker.Test();
            }
        }
        catch (Exception ex)
        {
            QuestPass.Client.QuestSkip.LogError($"QuestSkip: conditions manager failed: {ex}");
        }
    }

    private static ConditionProgressChecker? TryGetChecker(Quest quest, Condition condition)
    {
        try
        {
            return quest.ProgressCheckers[condition];
        }
        catch
        {
            // Not every condition type has a checker.
            return null;
        }
    }

    private static string DescribeChecker(Quest quest, Condition condition)
    {
        var checker = TryGetChecker(quest, condition);
        return checker == null ? "missing" : $"value={checker.CurrentValue}";
    }

    private static string RefreshQuestStatus(Quest quest)
    {
        try
        {
            var before = quest.QuestStatus;
            quest.CheckForStatusChange(false, false, true);
            var after = quest.QuestStatus;
            return before == after ? $"{after}" : $"{before}->{after}";
        }
        catch (Exception ex)
        {
            QuestPass.Client.QuestSkip.LogError($"QuestSkip: status refresh failed: {ex}");
            return "error";
        }
    }
}
