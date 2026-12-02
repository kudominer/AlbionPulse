using AlbionDataAvalonia.Items.Services;
using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Network.Models;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AlbionDataAvalonia.Network.Services;

/// <summary>
/// Computes cross-market arbitrage opportunities ("Flip Maker" data layer) from
/// passively-captured market orders.
///
/// Concept: buy the same item cheaply at one market (Buy market) and sell it at a
/// higher price at another market (Sell market).
///   - At the Buy market, we take the CHEAPEST sell order (AuctionType.offer) — the
///     price we actually pay to buy the item.
///   - At the Sell market, we take the HIGHEST buy order (AuctionType.request) — the
///     price we actually receive when selling the item.
///
/// Purely read-only: consumes the in-memory snapshot from <see cref="TradeService"/>
/// and makes NO network calls and NO uploads (Compliance: no Post/Put).
/// </summary>
public class MarketArbitrageService
{
    private readonly TradeService _tradeService;
    private readonly ItemsIdsService _itemsIdsService;

    /// <summary>Premium sell market fee/tax (4% tax + 2.5% setup = 6.5%).</summary>
    public const double SellFeeRatePremium = 0.065;

    /// <summary>Non-Premium sell market fee/tax (8% tax + 2.5% setup = 10.5%).</summary>
    public const double SellFeeRateNonPremium = 0.105;

    // MarketOrder.UnitPriceSilver is stored in the game's native unit (= silver * 10,000),
    // exactly as captured from the photon packets. All prices must be divided by this factor to
    // display real silver. (Trade.cs does the same: order.UnitPriceSilver / 10000.0.)
    private const ulong SilverUnitDivisor = 10_000;

    public MarketArbitrageService(TradeService tradeService, ItemsIdsService itemsIdsService)
    {
        _tradeService = tradeService;
        _itemsIdsService = itemsIdsService;
    }

    /// <summary>
    /// Computes cross-market scanner results from the in-memory snapshot.
    /// Supports Premium/Non-Premium tax rates, TTL expiration, server filtering,
    /// text search, and optional profitable-only filtering.
    /// </summary>
    public IReadOnlyList<ArbitrageOpportunity> Compute(
        int buyMarketLocationId = 3005,
        int sellMarketLocationId = 3003,
        bool usePremiumTax = true,
        int? serverId = null,
        TimeSpan? maxAge = null,
        string? searchText = null,
        bool onlyProfitable = false,
        bool sortByRoi = false)
    {
        var effectiveTtl = maxAge ?? TradeService.DefaultMarketOrderTtl;
        var snapshot = _tradeService.GetMarketOrdersSnapshot(effectiveTtl, serverId);
        if (snapshot.Count == 0)
        {
            Log.Debug("Market arbitrage: snapshot empty (buy {BuyId}, sell {SellId})", buyMarketLocationId, sellMarketLocationId);
            return Array.Empty<ArbitrageOpportunity>();
        }

        var sellFeeRate = usePremiumTax ? SellFeeRatePremium : SellFeeRateNonPremium;
        var normalizedSearch = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();
        var nowUtc = DateTime.UtcNow;

        var buyMarketName = GetMarketName(buyMarketLocationId);
        var sellMarketName = GetMarketName(sellMarketLocationId);

        var results = new List<ArbitrageOpportunity>();

        // Diagnostic counters
        int offersAtBuyMarket = 0;
        int requestsAtSellMarket = 0;
        int itemsBothMarkets = 0;
        int itemsOneMarket = 0;

        var groups = snapshot
            .GroupBy(o => (o.ItemTypeId, o.QualityLevel, o.EnchantmentLevel));

        foreach (var group in groups)
        {
            // Buy price: CHEAPEST offer (AuctionType.offer) at the buy market
            ulong? buyUnitPrice = null;
            // Sell price: HIGHEST request (AuctionType.request) at the sell market
            ulong? sellUnitPrice = null;
            // Raw packet prices (×10,000) used only for ordering the min/max comparison
            ulong? buyUnitRawPrice = null;
            ulong? sellUnitRawPrice = null;
            uint? offerAmount = null;
            uint? requestAmount = null;
            DateTime buyCapturedUtc = DateTime.MinValue;
            DateTime sellCapturedUtc = DateTime.MinValue;

            foreach (var order in group)
            {
                int marketId = AlbionLocations.ResolveMarketLocationId(order.LocationId);

                if (order.AuctionType == AuctionType.offer && marketId == buyMarketLocationId)
                {
                    offersAtBuyMarket++;
                    if (buyUnitPrice == null || order.UnitPriceSilver < buyUnitRawPrice)
                    {
                        buyUnitRawPrice = order.UnitPriceSilver;
                        buyUnitPrice = order.UnitPriceSilver / SilverUnitDivisor;
                        offerAmount = order.Amount;
                        buyCapturedUtc = order.CapturedAtUtc;
                    }
                }
                else if (order.AuctionType == AuctionType.request && marketId == sellMarketLocationId)
                {
                    requestsAtSellMarket++;
                    if (sellUnitPrice == null || order.UnitPriceSilver > sellUnitRawPrice)
                    {
                        sellUnitRawPrice = order.UnitPriceSilver;
                        sellUnitPrice = order.UnitPriceSilver / SilverUnitDivisor;
                        requestAmount = order.Amount;
                        sellCapturedUtc = order.CapturedAtUtc;
                    }
                }
            }

            // Skip items with no data at either market
            if (buyUnitPrice == null && sellUnitPrice == null)
            {
                continue;
            }

            ulong buyPrice = buyUnitPrice ?? 0;
            ulong sellPrice = sellUnitPrice ?? 0;
            bool hasBoth = buyPrice > 0 && sellPrice > 0;

            long netProfit;
            double roiPercent;
            if (hasBoth)
            {
                // Net profit = sell price after market fee − buy price
                netProfit = (long)(sellPrice * (1.0 - sellFeeRate)) - (long)buyPrice;
                roiPercent = (double)netProfit / buyPrice * 100.0;
                itemsBothMarkets++;
            }
            else
            {
                netProfit = 0;
                roiPercent = 0;
                itemsOneMarket++;
            }

            if (onlyProfitable && (!hasBoth || netProfit <= 0))
            {
                continue;
            }

            var itemName = _itemsIdsService.GetUsNameByUniqueName(group.Key.ItemTypeId);
            if (normalizedSearch != null
                && !itemName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase)
                && !group.Key.ItemTypeId.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var lastUpdatedUtc = buyCapturedUtc >= sellCapturedUtc ? buyCapturedUtc : sellCapturedUtc;
            if (lastUpdatedUtc == DateTime.MinValue)
            {
                lastUpdatedUtc = nowUtc;
            }

            results.Add(new ArbitrageOpportunity
            {
                ItemId = group.Key.ItemTypeId,
                ItemName = itemName,
                QualityLevel = group.Key.QualityLevel,
                EnchantmentLevel = group.Key.EnchantmentLevel,
                Amount = requestAmount ?? offerAmount ?? 0,
                BuyLocationId = buyMarketLocationId.ToString(),
                BuyLocationName = buyMarketName,
                SellLocationId = sellMarketLocationId.ToString(),
                SellLocationName = sellMarketName,
                BuyUnitSilver = buyPrice,
                SellUnitSilver = sellPrice,
                NetProfitSilver = netProfit,
                RoiPercent = roiPercent,
                LastUpdatedUtc = lastUpdatedUtc,
                FreshnessText = FormatFreshness(nowUtc, lastUpdatedUtc)
            });
        }

        Log.Debug("Market arbitrage: computed {Count} items (buy {BuyId} {BuyName}, sell {SellId} {SellName}; " +
            "premium={Premium}, snapshot {SnapshotCount}, offers@buy {OffersAtBuy}, requests@sell {RequestsAtSell}, both={Both}, one={One})",
            results.Count, buyMarketLocationId, buyMarketName, sellMarketLocationId, sellMarketName,
            usePremiumTax, snapshot.Count, offersAtBuyMarket, requestsAtSellMarket, itemsBothMarkets, itemsOneMarket);

        // Always rank items with BOTH buy & sell prices ahead of one-side items,
        // then sort by ROI % or NetProfit descending.
        IOrderedEnumerable<ArbitrageOpportunity> ordered = results
            .OrderByDescending(o => o.HasBothSides);

        ordered = sortByRoi
            ? ordered.ThenByDescending(o => o.RoiPercent).ThenByDescending(o => o.NetProfitSilver)
            : ordered.ThenByDescending(o => o.NetProfitSilver).ThenByDescending(o => o.RoiPercent);

        return ordered
            .ThenByDescending(o => o.BuyUnitSilver + o.SellUnitSilver)
            .ToList();
    }

    private static string FormatFreshness(DateTime nowUtc, DateTime capturedUtc)
    {
        var age = nowUtc - capturedUtc;
        if (age < TimeSpan.FromMinutes(1))
        {
            return "<1p";
        }

        if (age < TimeSpan.FromHours(1))
        {
            return $"{(int)age.TotalMinutes}p";
        }

        var hours = (int)age.TotalHours;
        var mins = age.Minutes;
        return mins > 0 ? $"{hours}g{mins}p" : $"{hours}g";
    }

    private string GetMarketName(int marketLocationId)
    {
        var location = AlbionLocations.Get(marketLocationId.ToString());
        if (location == null)
        {
            return marketLocationId.ToString();
        }
        return string.IsNullOrWhiteSpace(location.FriendlyName)
            ? location.Name
            : location.FriendlyName;
    }
}
