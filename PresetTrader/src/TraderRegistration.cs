using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;
using Path = System.IO.Path;

namespace PresetTrader;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class TraderRegistration(
    ISptLogger<TraderRegistration> logger,
    ModHelper modHelper,
    ImageRouter imageRouter,
    TraderConfig traderConfig,
    TimeUtil timeUtil,
    ICloner cloner,
    TradersTable tradersTable,
    LocaleTable localeTable,
    InsuranceConfig insuranceConfig
)
    : IOnLoad
{
    private const string InsuranceDialogueFile = "db/insuranceDialogue.json";

    // InsuranceController defaults to 75% for a trader missing from returnChancePercent,
    // and warns for every item it rolls
    private const double InsuranceReturnChancePercent = 100;

    private static readonly string[] _requiredInsuranceDialogueKeys = ["insuranceStart", "insuranceFound"];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());

        TraderBase? traderBase;
        try
        {
            traderBase = modHelper.GetJsonDataFromFile<TraderBase>(pathToMod, "db/base.json");
        }
        catch (Exception ex)
        {
            logger.Error($"[PresetTrader]: db/base.json could not be loaded, aborting trader registration ({ex.Message})");
            return Task.CompletedTask;
        }

        if (traderBase is null)
        {
            logger.Error("[PresetTrader]: db/base.json not found, aborting trader registration");
            return Task.CompletedTask;
        }

        if (traderBase.Id.IsEmpty)
        {
            logger.Error("[PresetTrader]: Trader id is missing, aborting trader registration");
            return Task.CompletedTask;
        }

        if (string.IsNullOrWhiteSpace(traderBase.Avatar))
        {
            logger.Error("[PresetTrader]: Trader avatar is missing, aborting trader registration");
            return Task.CompletedTask;
        }

        var insuranceDialogue = LoadInsuranceDialogue(pathToMod, traderBase);

        var traderImagePath = Path.Combine(pathToMod, "db", "headshot.jpg");
        if (!File.Exists(traderImagePath))
        {
            logger.Error($"[PresetTrader]: Trader image not found: {traderImagePath}");
            return Task.CompletedTask;
        }

        var traderAvatar = Path.ChangeExtension(traderBase.Avatar, null);
        imageRouter.AddRoute(traderAvatar, traderImagePath);

        if (traderConfig.UpdateTime.All(x => x.TraderId != traderBase.Id))
        {
            traderConfig.UpdateTime.Add(new UpdateTime
            {
                TraderId = traderBase.Id,
                Seconds = new MinMax<int>(
                    timeUtil.GetHoursAsSeconds(1),
                    timeUtil.GetHoursAsSeconds(2))
            });
        }

        if (!AddTraderWithEmptyAssortToDb(traderBase, insuranceDialogue))
        {
            return Task.CompletedTask;
        }

        if (traderBase.Insurance?.Availability == true)
        {
            insuranceConfig.ReturnChancePercent[traderBase.Id] = InsuranceReturnChancePercent;
        }

        AddTraderToLocales(
            traderBase,
            "PresetTrader",
            "Sells weapon presets built and saved in your stash.");

        logger.Debug(
            $"[PresetTrader]: Registered trader {traderBase.Id} ahead of profile validation");

        return Task.CompletedTask;
    }

    /// <summary>
    /// Mails are built from the trader's dialogue and that lookup is an indexer, so a missing key
    /// throws inside the end-of-raid handler. Disable the service instead of offering an insurer
    /// that cannot return anything.
    /// </summary>
    private Dictionary<string, List<string>?> LoadInsuranceDialogue(string pathToMod, TraderBase traderBase)
    {
        Dictionary<string, List<string>?>? dialogue;
        try
        {
            dialogue = modHelper.GetJsonDataFromFile<Dictionary<string, List<string>?>>(
                pathToMod,
                InsuranceDialogueFile);
        }
        catch (Exception ex)
        {
            logger.Error(
                $"[PresetTrader]: {InsuranceDialogueFile} could not be loaded; " +
                $"insurance is disabled because a return would fail at the end of a raid ({ex.Message})");

            if (traderBase.Insurance is not null)
            {
                traderBase.Insurance.Availability = false;
            }

            return [];
        }

        var missingKeys = _requiredInsuranceDialogueKeys
            .Where(key => dialogue?.GetValueOrDefault(key) is not { Count: > 0 })
            .ToList();

        if (missingKeys.Count > 0)
        {
            logger.Error(
                $"[PresetTrader]: {InsuranceDialogueFile} is missing {string.Join(", ", missingKeys)}; " +
                "insurance is disabled because a return would fail at the end of a raid");

            if (traderBase.Insurance is not null)
            {
                traderBase.Insurance.Availability = false;
            }

            return [];
        }

        return dialogue!;
    }

    private bool AddTraderWithEmptyAssortToDb(
        TraderBase traderDetails,
        Dictionary<string, List<string>?> dialogue)
    {
        var traderData = new Trader
        {
            Assort = new TraderAssort
            {
                Items = [],
                BarterScheme = new Dictionary<MongoId, List<List<BarterScheme>>>(),
                LoyalLevelItems = new Dictionary<MongoId, int>()
            },
            Base = cloner.Clone(traderDetails)!,
            QuestAssort = new()
            {
                { "Started", new() },
                { "Success", new() },
                { "Fail", new() }
            },
            Dialogue = dialogue
        };

        if (!tradersTable.TryAdd(traderDetails.Id, traderData))
        {
            logger.Error(
                $"[PresetTrader]: Failed to add trader {traderDetails.Id}, id already exists; aborting");

            return false;
        }

        return true;
    }

    private void AddTraderToLocales(
        TraderBase baseJson,
        string firstName,
        string description)
    {
        var newTraderId = baseJson.Id;
        var fullName = baseJson.Name;
        var nickName = baseJson.Nickname;
        var location = baseJson.Location;

        foreach (var (_, localeKvP) in localeTable.Global)
        {
            localeKvP.AddTransformer(localeData =>
            {
                if (localeData is null)
                {
                    return localeData;
                }

                localeData[$"{newTraderId} FullName"] = fullName;
                localeData[$"{newTraderId} FirstName"] = firstName;
                localeData[$"{newTraderId} Nickname"] = nickName ?? fullName;
                localeData[$"{newTraderId} Location"] = location ?? string.Empty;
                localeData[$"{newTraderId} Description"] = description;

                return localeData;
            });
        }
    }
}
