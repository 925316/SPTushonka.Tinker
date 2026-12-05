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

/// <summary>
/// Adds a SKIP button to every objective row of the quest window that is not done yet.
/// The button only changes local quest state; the game then hands the objective in the
/// normal way, so no server side mod is needed.
/// </summary>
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

    /// <summary>
    /// Value that satisfies the condition. "More than N" needs N+1, "less than N" needs N-1
    /// and "not equal to N" is satisfied by any other value; everything else wants exactly
    /// <c>condition.value</c>.
    /// </summary>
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

/// <summary>
/// The created button, independent of how it was obtained: a clone of the game's button or
/// a hand-built one. Both expose a UnityEvent that the skip handler listens to.
/// </summary>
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

        // Path 1: the trader quest screen has a handover button; clone it into its own row
        // so the layout stays exactly as the game made it.
        // Paths 2 and 3: the tasks screen has no handover button, so look for any button in
        // the window, and if there is none build one. Those live on the view itself and are
        // docked to the right, otherwise they would sit on top of the objective text.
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

    /// <summary>
    /// Looks for a button to copy: first under the objective view, then anywhere in the
    /// quest window so the tasks screen gets a button too.
    /// </summary>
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

    /// <summary>
    /// Last resort: build a button from scratch when the window contains no button at all.
    /// Mirrors the prefab Skipper builds (image + button + layout + text).
    /// </summary>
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

    /// <summary>Pins a button that is a direct child of the objective view to its right edge.</summary>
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

    /// <summary>
    /// Drives every path the game itself uses to advance a condition. Calling only
    /// CompleteConditionGeneric marks the row but leaves "place beacon" and "visit place"
    /// untouched, because those are tracked by the conditions manager and the profile
    /// variables, not by the generic completion.
    /// </summary>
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
            try
            {
                // The checker's getter is what the game polls, so pin it to the target value.
                ConditionProgressChecker? checker = null;
                try
                {
                    checker = quest.ProgressCheckers[condition];
                }
                catch
                {
                    // No checker for this condition type; the manager call below is then
                    // the only path.
                }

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
                    manager.SetConditionCurrentValue(profile, quest, condition, target, true);
                }
            }
            catch (Exception ex)
            {
                QuestPass.Client.QuestSkip.LogError($"QuestSkip: conditions manager failed for {conditionId}: {ex}");
            }

            try
            {
                // Single-target conditions such as "visit place" also carry their progress
                // in the profile variables, keyed by the target id.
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

        if (quest.IsConditionDone(condition))
        {
            handle.GameObject.SetActive(false);
            QuestPass.Client.QuestSkip.Log($"QuestSkip: completed condition {conditionId} of quest {quest.Id}");
            return;
        }

        QuestPass.Client.QuestSkip.LogWarning($"QuestSkip: condition {conditionId} of quest {quest.Id} did not complete");
    }
}
