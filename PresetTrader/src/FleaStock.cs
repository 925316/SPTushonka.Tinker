using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Ragfair;

namespace PresetTrader;

/// <summary>
/// Lists every template of type "Item" as one offer under a synthetic seller, keeping the dealer
/// page limited to the rotating assort. Must not read HandbookHelper: its price cache is a snapshot
/// built on first use, so reading it before the entries below are appended hides those items from
/// category browsing.
/// </summary>
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.HandbookCallbacks + 1)]
public class FleaStock(
    ISptLogger<FleaStock> logger,
    TemplateTable templateTable,
    RagfairOfferService ragfairOfferService,
    ItemConfig itemConfig
) : IOnLoad
{
    private const int OfferQuantity = 999999;
    private const long OfferLifetimeSeconds = 365L * 24L * 60L * 60L;
    private const double MinimumPrice = 1;
    private const string SellerNickname = "PresetTrader";

    // Level 0 root category, used when a template's ancestors never appear as a handbook item.
    private static readonly MongoId FallbackCategory = new("5b47574386f77428ca22b33e");

    private readonly MongoId _sellerId = new();
    private readonly int _sellerAid = Random.Shared.Next(1_000_000, int.MaxValue);

    private readonly List<(MongoId Tpl, double Price)> _catalog = [];
    private readonly Dictionary<MongoId, MongoId> _parentByTpl = new();
    private readonly Dictionary<MongoId, MongoId> _parentToCategory = new();
    private readonly Dictionary<MongoId, double> _handbookPrice = new();
    private readonly Dictionary<MongoId, List<double>> _siblingPrices = new();
    private readonly HashSet<MongoId> _handbookIds = new();
    private readonly HashSet<MongoId> _categoryIds = new();

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        BuildLookups();

        var injected = 0;

        foreach (var (tpl, template) in templateTable.Items)
        {
            // Class nodes ("Node") are not renderable items; everything else is listed.
            if (!string.Equals(template.Type, "Item", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (template.Properties is null)
            {
                logger.Warning($"[PresetTrader]: Template {tpl} has no properties, excluding it from the flea catalog");
                continue;
            }

            var price = ResolvePrice(tpl);
            injected += EnsureHandbookEntry(tpl, price);

            _catalog.Add((tpl, price));
        }

        logger.Debug(
            $"[PresetTrader]: Flea catalog holds {_catalog.Count} item(s), {injected} handbook entry/entries injected");

        return Task.CompletedTask;
    }

    public int Publish(MongoId traderId)
    {
        // Trader offers would be indexed under the trader id; clear them so a future
        // switch back to Creator.Trader cannot double up.
        ragfairOfferService.RemoveAllOffersByTrader(traderId);
        RemovePreviousOffers();

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var published = 0;
        var failed = 0;
        Exception? firstError = null;

        foreach (var (tpl, price) in _catalog)
        {
            try
            {
                if (!templateTable.Items.TryGetValue(tpl, out var template) || template.Properties is null)
                {
                    failed++;
                    continue;
                }

                var offer = CreateFleaOffer(tpl, template, price, now);
                ragfairOfferService.AddOffer(offer);

                if (ragfairOfferService.GetOfferByOfferId(offer.Id) is null)
                {
                    failed++;
                    continue;
                }

                published++;
            }
            catch (Exception ex)
            {
                firstError ??= ex;
                failed++;
            }
        }

        logger.Debug($"[PresetTrader]: Published {published} item(s) to the flea market");

        if (failed > 0)
        {
            logger.Warning(
                $"[PresetTrader]: Failed to publish {failed} item(s) to the flea market ({firstError?.Message})");
        }

        return published;
    }

    private void BuildLookups()
    {
        foreach (var (tpl, template) in templateTable.Items)
        {
            if (!template.Parent.IsEmpty)
            {
                _parentByTpl[tpl] = template.Parent;
            }
        }

        foreach (var category in templateTable.Handbook.Categories)
        {
            _categoryIds.Add(category.Id);
        }

        if (itemConfig.HandbookPriceOverride is not null)
        {
            foreach (var (tpl, priceOverride) in itemConfig.HandbookPriceOverride)
            {
                if (priceOverride is null)
                {
                    continue;
                }

                var entry = templateTable.Handbook.Items.FirstOrDefault(item => item.Id == tpl);
                if (entry is null)
                {
                    entry = new HandbookItem
                    {
                        Id = tpl,
                        ParentId = priceOverride.ParentId,
                        Price = priceOverride.Price
                    };
                    templateTable.Handbook.Items.Add(entry);
                }

                entry.Price = priceOverride.Price;
                entry.ParentId = priceOverride.ParentId;
            }
        }

        foreach (var entry in templateTable.Handbook.Items)
        {
            _handbookIds.Add(entry.Id);

            var entryPrice = entry.Price ?? 0;
            var hasPrice = entryPrice > 0 && double.IsFinite(entryPrice);
            if (hasPrice)
            {
                _handbookPrice[entry.Id] = entryPrice;
            }

            if (!_parentByTpl.TryGetValue(entry.Id, out var parent))
            {
                continue;
            }

            _parentToCategory.TryAdd(parent, entry.ParentId);

            if (hasPrice)
            {
                if (!_siblingPrices.TryGetValue(parent, out var prices))
                {
                    prices = [];
                    _siblingPrices[parent] = prices;
                }

                prices.Add(entryPrice);
            }
        }

        foreach (var prices in _siblingPrices.Values)
        {
            prices.Sort();
        }
    }

    private double ResolvePrice(MongoId tpl)
    {
        // Read the tables directly; HandbookHelper.GetItemMaxPrice would hydrate its cache
        // before the entries injected below exist.
        var handbookPrice = _handbookPrice.TryGetValue(tpl, out var fromHandbook) ? fromHandbook : 0;
        var dynamicPrice = templateTable.Prices.TryGetValue(tpl, out var fromTable) ? fromTable : 0;
        if (!double.IsFinite(handbookPrice))
        {
            handbookPrice = 0;
        }

        if (!double.IsFinite(dynamicPrice))
        {
            dynamicPrice = 0;
        }

        var price = Math.Max(handbookPrice, dynamicPrice);

        if (price >= MinimumPrice)
        {
            return Math.Min(Math.Round(price), int.MaxValue);
        }

        return InferFromSiblings(tpl);
    }

    /// <summary>
    /// Items with no handbook entry have no price source. Take the median of the priced items
    /// sharing the nearest priced ancestor, so the listing is neither free nor wildly off.
    /// </summary>
    private double InferFromSiblings(MongoId tpl)
    {
        var current = tpl;

        for (var depth = 0; depth < 32; depth++)
        {
            if (!_parentByTpl.TryGetValue(current, out var parent) || parent.IsEmpty)
            {
                break;
            }

            if (_siblingPrices.TryGetValue(parent, out var prices) && prices.Count > 0)
            {
                return Math.Clamp(Math.Round(prices[prices.Count / 2]), MinimumPrice, int.MaxValue);
            }

            current = parent;
        }

        return MinimumPrice;
    }

    /// <summary>
    /// The client builds the flea item list from the handbook tree, so a template without an
    /// entry cannot be browsed. Attach it to the category its siblings use.
    /// </summary>
    private int EnsureHandbookEntry(MongoId tpl, double price)
    {
        if (_handbookIds.Contains(tpl))
        {
            return 0;
        }

        templateTable.Handbook.Items.Add(
            new HandbookItem
            {
                Id = tpl,
                ParentId = ResolveCategory(tpl),
                Price = price
            });

        _handbookIds.Add(tpl);

        return 1;
    }

    private MongoId ResolveCategory(MongoId tpl)
    {
        var current = tpl;

        for (var depth = 0; depth < 32; depth++)
        {
            if (!_parentByTpl.TryGetValue(current, out var parent) || parent.IsEmpty)
            {
                break;
            }

            if (_parentToCategory.TryGetValue(parent, out var category))
            {
                return category;
            }

            if (_categoryIds.Contains(parent))
            {
                return parent;
            }

            current = parent;
        }

        return FallbackCategory;
    }

    private RagfairOffer CreateFleaOffer(MongoId tpl, TemplateItem template, double price, long now)
    {
        var rootId = new MongoId();
        var stack = template.Properties.StackMaxSize > 1 ? template.Properties.StackMaxSize : OfferQuantity;
        var upd = new Upd
        {
            StackObjectsCount = stack,
            UnlimitedCount = true
        };
        var root = new Item
        {
            Id = rootId,
            Template = tpl,
            ParentId = "hideout",
            SlotId = "hideout",
            Upd = upd
        };

        HydrateCondition(upd, template.Properties);

        // Must stay non-trader and non-fake-player: trader offers are only displayable
        // while their root exists in that trader's assort, fake ones are capped per tpl.
        return new RagfairOffer
        {
            Id = new MongoId(),
            InternalId = 0,
            User = new RagfairOfferUser
            {
                Id = _sellerId,
                MemberType = MemberCategory.Default,
                Nickname = SellerNickname,
                Rating = 1,
                IsRatingGrowing = false,
                Aid = _sellerAid
            },
            Root = rootId,
            Items = [root],
            ItemsCost = price,
            Requirements = [new OfferRequirement { TemplateId = Money.ROUBLES, Count = price }],
            RequirementsCost = price,
            SummaryCost = price,
            StartTime = now,
            EndTime = now + OfferLifetimeSeconds,
            LoyaltyLevel = 1,
            SellInOnePiece = false,
            Locked = false,
            Quantity = OfferQuantity
        };
    }

    /// <summary>
    /// Follows RagfairOfferGenerator.AddMissingConditions, plus a dogtag branch it lacks: dogtag
    /// templates are listed here but never by the vanilla generator, so they arrive with no
    /// owner fields unless one is written.
    /// </summary>
    private void HydrateCondition(Upd upd, TemplateItemProperties props)
    {
        if (props.DogTagQualities ?? false)
        {
            upd.Dogtag = new UpdDogtag
            {
                AccountId = _sellerId.ToString(),
                ProfileId = _sellerId.ToString(),
                Nickname = SellerNickname,
                Side = DogtagSide.Usec,
                Level = 1,
                Time = DateTimeOffset.UtcNow.ToString("o")
            };

            return;
        }

        if (props.Durability is { } durability && durability > 0)
        {
            upd.Repairable = new UpdRepairable { Durability = durability, MaxDurability = durability };

            return;
        }

        if (props.MaxHpResource > 0)
        {
            upd.MedKit = new UpdMedKit { HpResource = props.MaxHpResource };

            return;
        }

        if (props.MaximumNumberOfUsage is not null)
        {
            upd.Key = new UpdKey { NumberOfUsages = 0 };

            return;
        }

        if (props.MaxResource > 1 && props.FoodUseTime is not null)
        {
            upd.FoodDrink = new UpdFoodDrink { HpPercent = props.MaxResource };

            return;
        }

        if (props.MaxRepairResource is not null)
        {
            upd.RepairKit = new UpdRepairKit { Resource = props.MaxRepairResource };
        }
    }

    private void RemovePreviousOffers()
    {
        var ownOfferIds = ragfairOfferService
            .GetOffers()
            .Where(offer => offer.User.Id == _sellerId)
            .Select(offer => offer.Id)
            .ToList();

        foreach (var offerId in ownOfferIds)
        {
            ragfairOfferService.RemoveOfferById(offerId);
        }
    }
}
