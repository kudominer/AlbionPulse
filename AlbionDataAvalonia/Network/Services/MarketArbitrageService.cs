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
/// higher price at another market (Sell market). Buy side = AuctionType.request
/// (players' buy orders), sell side = AuctionType.offer (players' sell orders).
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
    /// Defaults: Buy at the Black Market (3003), Sell at the Caerleon Market (3005).
    /// </summary>
    /// <param name="buyMarketLocationId">Market location id where we buy (requests).</param>
    /// <param name="sellMarketLocationId">Market location id where we sell (offers).</param>
    public IReadOnlyList<ArbitrageOpportunity> Compute(int buyMarketLocationId = 3003, int sellMarketLocationId = 3005)
    {
        var snapshot = _tradeService.GetMarketOrdersSnapshot();
        if (snapshot.Count == 0)
        {
            return Array.Empty<ArbitrageOpportunity>();
        }

        var buyMarketName = GetMarketName(buyMarketLocationId);
        var sellMarketName = GetMarketName(sellMarketLocationId);

        var opportunities = new List<ArbitrageOpportunity>();

        var groups = snapshot
            .GroupBy(o => (o.ItemTypeId, o.QualityLevel, o.EnchantmentLevel));

        foreach (var group in groups)
        {
            // Sell price: lowest offer (AuctionType.offer) unit price at the Sell market.
            ulong? sellUnitPrice = null;
            uint? offerAmount = null;

            // Buy price: highest request (AuctionType.request) unit price at the Buy market.
            ulong? buyUnitPrice = null;
            uint? requestAmount = null;

            foreach (var order in group)
            {
                int marketId = AlbionLocations.ResolveMarketLocationId(order.LocationId);

                if (order.AuctionType == AuctionType.offer && marketId == sellMarketLocationId)
                {
                    if (sellUnitPrice == null || order.UnitPriceSilver < sellUnitPrice.Value)
                    {
                        sellUnitPrice = order.UnitPriceSilver;
                        offerAmount = order.Amount;
                    }
                }
                else if (order.AuctionType == AuctionType.request && marketId == buyMarketLocationId)
                {
                    if (buyUnitPrice == null || order.UnitPriceSilver > buyUnitPrice.Value)
                    {
                        buyUnitPrice = order.UnitPriceSilver;
                        requestAmount = order.Amount;
                    }
                }
            }

            if (sellUnitPrice == null || buyUnitPrice == null || sellUnitPrice.Value == 0)
            {
                continue;
            }

            long netProfit = (long)(buyUnitPrice.Value - sellUnitPrice.Value) - (long)(sellUnitPrice.Value * SellFeeRate);
            if (netProfit <= 0)
            {
                continue;
            }

            double roiPercent = (double)netProfit / sellUnitPrice.Value * 100.0;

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

        Log.Debug("Market arbitrage: computed {Count} opportunities (buy market {BuyId}, sell market {SellId})",
            opportunities.Count, buyMarketLocationId, sellMarketLocationId);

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
