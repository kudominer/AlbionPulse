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

    public MarketArbitrageService(TradeService tradeService, ItemsIdsService itemsIdsService)
    {
        _tradeService = tradeService;
        _itemsIdsService = itemsIdsService;
    }

    /// <summary>
    /// Computes arbitrage opportunities between a Buy market and a Sell market.
    /// Defaults (AFM flipper): Buy at the Caerleon Market (3005) — cheapest offers,
    /// Sell to the Black Market (3003) — highest requests.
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

        var opportunities = new List<ArbitrageOpportunity>();

        // Diagnostic counters to verify the captured data actually lines up with the
        // selected buy/sell markets. Helps catch location-assignment regressions.
        int offersAtBuyMarket = 0;
        int requestsAtSellMarket = 0;
        int ignoredUnknownLocation = 0;

        var groups = snapshot
            .GroupBy(o => (o.ItemTypeId, o.QualityLevel, o.EnchantmentLevel));

        foreach (var group in groups)
        {
            // Buy price: CHEAPEST sell order (AuctionType.offer) at the Buy market —
            // the price we pay to acquire the item there.
            ulong? buyUnitPrice = null;
            uint? offerAmount = null;

            // Sell price: HIGHEST buy order (AuctionType.request) at the Sell market —
            // the price we receive when selling the item there.
            ulong? sellUnitPrice = null;
            uint? requestAmount = null;

            foreach (var order in group)
            {
                int marketId = AlbionLocations.ResolveMarketLocationId(order.LocationId);

                if (order.AuctionType == AuctionType.offer && marketId == buyMarketLocationId)
                {
                    offersAtBuyMarket++;
                    if (buyUnitPrice == null || order.UnitPriceSilver < buyUnitPrice.Value)
                    {
                        buyUnitPrice = order.UnitPriceSilver;
                        offerAmount = order.Amount;
                    }
                }
                else if (order.AuctionType == AuctionType.request && marketId == sellMarketLocationId)
                {
                    requestsAtSellMarket++;
                    if (sellUnitPrice == null || order.UnitPriceSilver > sellUnitPrice.Value)
                    {
                        sellUnitPrice = order.UnitPriceSilver;
                        requestAmount = order.Amount;
                    }
                }
                else
                {
                    ignoredUnknownLocation++;
                }
            }

            if (sellUnitPrice == null || buyUnitPrice == null || buyUnitPrice.Value == 0)
            {
                continue;
            }

            long netProfit = (long)(sellUnitPrice.Value - buyUnitPrice.Value) - (long)(sellUnitPrice.Value * SellFeeRate);
            if (netProfit <= 0)
            {
                continue;
            }

            double roiPercent = (double)netProfit / buyUnitPrice.Value * 100.0;

            opportunities.Add(new ArbitrageOpportunity
            {
                ItemId = group.Key.ItemTypeId,
                ItemName = _itemsIdsService.GetUsNameByUniqueName(group.Key.ItemTypeId),
                QualityLevel = group.Key.QualityLevel,
                EnchantmentLevel = group.Key.EnchantmentLevel,
                Amount = requestAmount ?? 0,
                BuyLocationId = buyMarketLocationId.ToString(),
                BuyLocationName = buyMarketName,
                SellLocationId = sellMarketLocationId.ToString(),
                SellLocationName = sellMarketName,
                BuyUnitSilver = buyUnitPrice.Value,
                SellUnitSilver = sellUnitPrice.Value,
                NetProfitSilver = netProfit,
                RoiPercent = roiPercent
            });
        }

        Log.Debug("Market arbitrage: computed {Count} opportunities (buy market {BuyId} {BuyName}, sell market {SellId} {SellName}; " +
            "snapshot {SnapshotCount}, offers@buy {OffersAtBuy}, requests@sell {RequestsAtSell}, ignored {Ignored})",
            opportunities.Count, buyMarketLocationId, buyMarketName, sellMarketLocationId, sellMarketName,
            snapshot.Count, offersAtBuyMarket, requestsAtSellMarket, ignoredUnknownLocation);

        return opportunities
            .OrderByDescending(o => o.NetProfitSilver)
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
