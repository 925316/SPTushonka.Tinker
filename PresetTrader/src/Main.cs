using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using Path = System.IO.Path;

namespace PresetTrader;

[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class Main(
    ISptLogger<Main> logger,
    ModHelper modHelper,
    Refresher refresher,
    FleaStock fleaStock,
    IEnumerable<IRuntimePatch> patches
)
    : IOnLoad
{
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
            logger.Error($"[PresetTrader]: db/base.json could not be loaded, aborting preset population ({ex.Message})");
            return Task.CompletedTask;
        }

        if (traderBase is null || traderBase.Id.IsEmpty)
        {
            logger.Error("[PresetTrader]: db/base.json not found or has no trader id, aborting preset population");
            return Task.CompletedTask;
        }

        var modConfig = LoadConfig(pathToMod);
        refresher.SetTraderId(traderBase.Id);
        refresher.ConfigureBuiltInWeaponPresets(modConfig.BuiltInWeaponPresets.Enabled);
        refresher.ConfigureRounds(modConfig.GunsmithPresets.Enabled, modConfig.KeyPacks.Enabled);
        try
        {
            refresher.InitialLoad();
        }
        catch (Exception ex)
        {
            logger.Error($"[PresetTrader]: Initial preset load failed ({ex})");
        }

        try
        {
            fleaStock.Publish(traderBase.Id);
        }
        catch (Exception ex)
        {
            logger.Error($"[PresetTrader]: Could not publish flea stock ({ex.Message})");
        }

        TradePatch.Attach(refresher);
        AssortReadGatePatch.Attach(refresher);
        AssortResetGatePatch.Attach(refresher);

        foreach (var patch in patches)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception ex)
            {
                logger.Error($"[PresetTrader]: Could not enable patch {patch.GetType().Name}: {ex}");
            }
        }

        return Task.CompletedTask;
    }

    private ModConfig LoadConfig(string pathToMod)
    {
        var config = new ModConfig();
        var configPath = Path.Combine(pathToMod, "db", "config.jsonc");

        try
        {
            if (!File.Exists(configPath))
            {
                logger.Debug("[PresetTrader]: db/config.jsonc not found, using defaults");
                return config;
            }

            var raw = File.ReadAllText(configPath);
            if (string.IsNullOrWhiteSpace(raw))
            {
                logger.Debug("[PresetTrader]: db/config.jsonc is empty, using defaults");
                return config;
            }

            var root = JsonNode.Parse(
                raw,
                documentOptions: new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                });

            if (root is not JsonObject rootObject)
            {
                logger.Warning("[PresetTrader]: db/config.jsonc is not a JSON object, using defaults");
                return config;
            }

            config.BuiltInWeaponPresets = new WeaponPresetsConfig
            {
                Enabled = ReadEnabled(rootObject, "BuiltInWeaponPresets", "WeaponPresets", false)
            };
            config.KeyPacks = new KeyPacksConfig
            {
                Enabled = ReadEnabled(rootObject, "KeyPacks", "KeyPacks", false)
            };
            config.GunsmithPresets = new GunsmithPresetsConfig
            {
                Enabled = ReadEnabled(rootObject, "GunsmithPresets", "GunsmithPresets", true)
            };

            return config;
        }
        catch (Exception ex)
        {
            logger.Warning($"[PresetTrader]: db/config.jsonc could not be loaded, using defaults ({ex.Message})");
            return config;
        }
    }

    private bool ReadEnabled(JsonObject root, string firstKey, string fallbackKey, bool enabled)
    {
        JsonObject? section = null;

        section = GetProperty(root, firstKey) as JsonObject ?? GetProperty(root, fallbackKey) as JsonObject;

        if (section is not null
            && GetProperty(section, "Enabled") is JsonValue enabledValue
            && enabledValue.TryGetValue<bool>(out var parsed))
        {
            return parsed;
        }

        return enabled;
    }

    private static JsonNode? GetProperty(JsonObject obj, string name)
    {
        foreach (var (key, value) in obj)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return null;
    }
}
