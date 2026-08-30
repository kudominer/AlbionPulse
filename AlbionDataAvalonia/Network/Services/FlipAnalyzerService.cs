using AlbionDataAvalonia.DB;
using AlbionDataAvalonia.Items.Services;
using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Locations.Models;
using AlbionDataAvalonia.Network.Models;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services;

public class FlipAnalyzerService
{
    private readonly ItemsIdsService _itemsIdsService;

    public FlipAnalyzerService(ItemsIdsService itemsIdsService)
    {
        _itemsIdsService = itemsIdsService;
    }

    private sealed class BuyLot
    {
        public Trade Source { get; }
        public int AmountRemaining { get; set; }
        public double UnitSilver => Source.UnitSilver;
        public DateTime BuyDate => Source.DateTime;
        public AlbionLocation? Location => Source.Location;

        public BuyLot(Trade source)
        {
            Source = source;
            AmountRemaining = source.Amount;
        }
    }

    public async Task<(List<ClosedFlip> ClosedFlips, List<OpenFlip> OpenFlips, FlipSummary Summary, List<string> DiscoveredLocations)> AnalyzeAsync(
        bool crossCity = true,
        int? serverId = null,
        string? locationName = null,
        string? searchText = null,
        DateTime? fromDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            List<Trade> trades;
            using (var db = new LocalContext())
            {
                var query = db.Trades
                    .Where(x => !x.Deleted);

                if (serverId.HasValue)
                {
                    query = query.Where(x => x.AlbionServerId == serverId);
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(x => x.DateTime >= fromDate.Value);
                }

                trades = await query
                    .OrderBy(x => x.DateTime)
                    .ToListAsync(cancellationToken);
            }

            var discoveredLocations = new HashSet<string>();

            foreach (var trade in trades)
            {
                trade.Location = AlbionLocations.ResolveStoredLocation(trade.RawLocationId, trade.LocationId);
                trade.ItemName = _itemsIdsService.GetUsNameByUniqueName(trade.ItemId);
                if (!string.IsNullOrWhiteSpace(trade.Location?.FriendlyName))
                {
                    discoveredLocations.Add(trade.Location.FriendlyName);
                }
            }

            // Grouping key for FIFO matching
            var closedFlips = new List<ClosedFlip>();
            var openFlips = new List<OpenFlip>();

            var groupedTrades = trades.GroupBy(t => crossCity
                ? $"{t.AlbionServerId}_{t.ItemId}_{t.QualityLevel}"
                : $"{t.AlbionServerId}_{t.ItemId}_{t.QualityLevel}_{t.LocationId}");

            foreach (var group in groupedTrades)
            {
                var buyQueue = new Queue<BuyLot>();

                foreach (var trade in group)
                {
                    if (trade.Operation == TradeOperation.Buy)
                    {
                        buyQueue.Enqueue(new BuyLot(trade));
                    }
                    else if (trade.Operation == TradeOperation.Sell)
                    {
                        var sellNeeded = trade.Amount;
                        var hasPremium = trade.HasPremium ?? true;
                        var taxPercent = hasPremium ? 0.065 : 0.13; // 2.5% + 4% or 5% + 8%

                        while (sellNeeded > 0 && buyQueue.Count > 0)
                        {
                            var currentBuy = buyQueue.Peek();
                            var matchedAmount = Math.Min(sellNeeded, currentBuy.AmountRemaining);

                            closedFlips.Add(new ClosedFlip
                            {
                                ItemId = trade.ItemId,
                                ItemName = trade.ItemName,
                                QualityLevel = trade.QualityLevel > 0 ? trade.QualityLevel : currentBuy.Source.QualityLevel,
                                Amount = matchedAmount,
                                BuyDate = currentBuy.BuyDate,
                                SellDate = trade.DateTime,
                                BuyLocation = currentBuy.Location,
                                SellLocation = trade.Location,
                                BuyUnitSilver = currentBuy.UnitSilver,
                                SellUnitSilver = trade.UnitSilver,
                                TaxPercent = taxPercent
                            });

                            currentBuy.AmountRemaining -= matchedAmount;
                            sellNeeded -= matchedAmount;

                            if (currentBuy.AmountRemaining <= 0)
                            {
                                buyQueue.Dequeue();
                            }
                        }
                    }
                }

                // Remaining lots in buyQueue are open inventory
                if (buyQueue.Count > 0)
                {
                    var remainingLots = buyQueue.ToList();
                    var totalRem = remainingLots.Sum(l => l.AmountRemaining);
                    if (totalRem > 0)
                    {
                        var sample = remainingLots[0].Source;
                        var totalInvest = remainingLots.Sum(l => l.UnitSilver * l.AmountRemaining);
                        var avgUnit = totalInvest / totalRem;
                        var locations = string.Join(", ", remainingLots
                            .Select(l => l.Location?.FriendlyName ?? "Unknown")
                            .Distinct());

                        openFlips.Add(new OpenFlip
                        {
                            ItemId = sample.ItemId,
                            ItemName = sample.ItemName,
                            QualityLevel = sample.QualityLevel,
                            AmountRemaining = totalRem,
                            FirstBuyDate = remainingLots.Min(l => l.BuyDate),
                            LastBuyDate = remainingLots.Max(l => l.BuyDate),
                            AverageBuyUnitSilver = Math.Round(avgUnit, 2),
                            LocationSummary = locations
                        });
                    }
                }
            }

            // Apply post-match UI filters (e.g. location, search text)
            if (!string.IsNullOrWhiteSpace(locationName) && locationName != "All" && locationName != "Tất cả")
            {
                closedFlips = closedFlips.Where(f => (f.BuyLocation?.FriendlyName == locationName || f.SellLocation?.FriendlyName == locationName)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var lower = searchText.ToLowerInvariant();
                closedFlips = closedFlips.Where(f => f.ItemName.ToLowerInvariant().Contains(lower) || f.ItemId.ToLowerInvariant().Contains(lower)).ToList();
                openFlips = openFlips.Where(f => f.ItemName.ToLowerInvariant().Contains(lower) || f.ItemId.ToLowerInvariant().Contains(lower)).ToList();
            }

            // Order closed flips by latest sell date first
            closedFlips = closedFlips.OrderByDescending(f => f.SellDate).ToList();
            openFlips = openFlips.OrderByDescending(f => f.LastBuyDate).ToList();

            // Calculate Summary
            var summary = new FlipSummary
            {
                TotalClosedFlips = closedFlips.Count,
                TotalNetProfitSilver = Math.Round(closedFlips.Sum(f => f.NetProfitSilver), 2),
                AverageRoiPercent = closedFlips.Count > 0 ? Math.Round(closedFlips.Average(f => f.RoiPercent), 2) : 0,
                WinRatePercent = closedFlips.Count > 0 ? Math.Round((double)closedFlips.Count(f => f.NetProfitSilver > 0) / closedFlips.Count * 100.0, 1) : 0,
                TotalInvestedOpenSilver = Math.Round(openFlips.Sum(f => f.TotalInvestedSilver), 2),
                TotalGrossRevenueSilver = Math.Round(closedFlips.Sum(f => f.TotalSellSilver), 2)
            };

            return (closedFlips, openFlips, summary, discoveredLocations.OrderBy(x => x).ToList());
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error analyzing flips");
            return ([], [], new FlipSummary(), []);
        }
    }
}
