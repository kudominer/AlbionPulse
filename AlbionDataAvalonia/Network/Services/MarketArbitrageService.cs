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

    /// <summary>Default sell market fee/tax (6.5%) applied on the sell price, mirroring FlipAnalyzerService's 0.065 premium.</summary>
    private const double SellFeeRate = 0.065;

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
    /// Shows ALL items that have been scanned — items with both a buy-side offer
    /// and a sell-side request display calculated profit; items at only one market
    /// still appear with the available price (the other side shows 0).
    /// </summary>
    /// <param name="buyMarketLocationId">Market location id where we buy (cheapest sell/offer order).</param>
    /// <param name="sellMarketLocationId">Market location id where we sell (highest buy/request order).</param>
    public IReadOnlyList<ArbitrageOpportunity> Compute(int buyMarketLocationId = 3005, int sellMarketLocationId = 3003)
    {
        var snapshot = _tradeService.GetMarketOrdersSnapshot();
        if (snapshot.Count == 0)
        {
            Log.Debug("Market arbitrage: snapshot empty (buy {BuyId}, sell {SellId})", buyMarketLocationId, sellMarketLocationId);
            return Array.Empty<ArbitrageOpportunity>();
        }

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

            foreach (var order in group)
            {
                int marketId = AlbionLocations.ResolveMarketLocationId(order.LocationId);

                if (order.AuctionType == AuctionType.offer && marketId == buyMarketLocationId)
                {
                    offersAtBuyMarket++;
                    // Compare on the raw packet value (a constant divisor doesn't change the order),
                    // but store the silver value (divide by 10,000) for display and math.
                    if (buyUnitPrice == null || order.UnitPriceSilver < buyUnitRawPrice)
                    {
                        buyUnitRawPrice = order.UnitPriceSilver;
                        buyUnitPrice = order.UnitPriceSilver / SilverUnitDivisor;
                        offerAmount = order.Amount;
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

            // Calculate profit only when both sides exist
            long netProfit;
            double roiPercent;
            if (buyPrice > 0 && sellPrice > 0)
            {
                // Net profit = sell price after 6.5% fee − buy price
                // i.e. what you actually receive when selling minus what you paid to buy
                netProfit = (long)(sellPrice * (1.0 - SellFeeRate)) - (long)buyPrice;
                roiPercent = (double)netProfit / buyPrice * 100.0;
            }
            else
            {
                netProfit = 0;
                roiPercent = 0;
            }

            if (buyPrice > 0 && sellPrice > 0)
            {
                itemsBothMarkets++;
            }
            else
            {
                itemsOneMarket++;
            }

            results.Add(new ArbitrageOpportunity
            {
                ItemId = group.Key.ItemTypeId,
                ItemName = _itemsIdsService.GetUsNameByUniqueName(group.Key.ItemTypeId),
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
                RoiPercent = roiPercent
            });
        }

        Log.Debug("Market arbitrage: computed {Count} items (buy {BuyId} {BuyName}, sell {SellId} {SellName}; " +
            "snapshot {SnapshotCount}, offers@buy {OffersAtBuy}, requests@sell {RequestsAtSell}, both={Both}, one={One})",
            results.Count, buyMarketLocationId, buyMarketName, sellMarketLocationId, sellMarketName,
            snapshot.Count, offersAtBuyMarket, requestsAtSellMarket, itemsBothMarkets, itemsOneMarket);

        // Sort: profitable first (descending), then items with both sides, then one-side items
        return results
            .OrderByDescending(o => o.NetProfitSilver)
            .ThenByDescending(o => o.BuyUnitSilver > 0 && o.SellUnitSilver > 0 ? 1 : 0)
            .ThenByDescending(o => o.BuyUnitSilver + o.SellUnitSilver)
            .ToList();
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
