using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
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

        var template = __instance._handoverButton;
        if (template == null || quest == null || condition == null || questController == null)
        {
            return;
        }

        if (quest.IsConditionDone(condition))
        {
            return;
        }

        var parent = template.transform.parent;
        if (parent == null || parent.Find(QuestSkip.ButtonName) != null)
        {
            return;
        }

        DefaultUIButton button;
        try
        {
            button = UnityEngine.Object.Instantiate(template, parent);
        }
        catch (Exception ex)
        {
            QuestSkip.LogError($"QuestSkip: cannot clone the handover button: {ex}");
            return;
        }

        button.gameObject.name = QuestSkip.ButtonName;
        button.SetRawText("SKIP", 22);
        if (button._layoutElement != null)
        {
            button._layoutElement.minWidth = 100f;
        }

        button.OnClick.RemoveAllListeners();
        button.OnClick.AddListener((UnityAction)(() => Confirm(button, quest, condition, questController)));
        button.gameObject.SetActive(QuestSkip.AlwaysDisplay?.Value == true);
    }

    private static void Confirm(DefaultUIButton button, Quest quest, Condition condition, QuestController controller)
    {
        try
        {
            ItemUiContext.Instance.ShowMessageWindow(
                description: "Skip this objective?",
                acceptAction: () => Complete(button, quest, condition, controller),
                cancelAction: () => { },
                caption: "QuestPass"
            );
        }
        catch (Exception ex)
        {
            QuestSkip.LogError($"QuestSkip: cannot open the confirmation: {ex}");
        }
    }

    private static void Complete(DefaultUIButton button, Quest quest, Condition condition, QuestController controller)
    {
        try
        {
            controller.CompleteConditionGeneric(quest, condition);
            button.gameObject.SetActive(false);
            QuestSkip.Log($"QuestSkip: completed condition {condition.id} of quest {quest.Id}");
        }
        catch (Exception ex)
        {
            QuestSkip.LogError($"QuestSkip: cannot complete condition {condition.id}: {ex}");
        }
    }
}
