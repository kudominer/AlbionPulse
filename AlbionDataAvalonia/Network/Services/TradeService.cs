using AlbionDataAvalonia.DB;
using AlbionDataAvalonia.Items.Services;
using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.State;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services;

public class TradeService
{
    private readonly PlayerState _playerState;
    private readonly ItemsIdsService _itemsIdsService;
    private readonly MailService _mailService;
    private List<Trade> Trades { get; set; } = new();

    // Market order cache keyed by MarketOrder.Id. Uses a ConcurrentDictionary so lookups
    // and snapshots are fast and duplicates are naturally avoided. Cap raised to ~20000 so a
    // browsing session covering BOTH the Caerleon Market offers AND the Black Market requests
    // stays in cache at once — a smaller FIFO (5000) evicted one side, leaving the other side
    // alone and making the cross-market scanner look empty even though data was captured.
    private const int MarketOrdersCacheCapacity = 20000;
    private readonly ConcurrentDictionary<ulong, MarketOrder> marketOrdersCache = new ConcurrentDictionary<ulong, MarketOrder>();
    // True FIFO insertion order for stable eviction. ConcurrentDictionary.Keys order is
    // unspecified, so evicting Keys.FirstOrDefault() was effectively random and could drop a
    // freshly-captured order right after it was added.
    private readonly Queue<ulong> orderInsertionOrder = new Queue<ulong>();
    private Trade? unconfirmedTrade = null;

    public Action<Trade>? OnTradeAdded;

    /// <summary>
    /// Raised after each batch of market orders is written to the cache by <see cref="AddMarketOrdersToCache"/>.
    /// Consumers (e.g. the arbitrage scanner) subscribe here to refresh when new passive-captured data arrives.
    /// </summary>
    public event Action? OnMarketOrdersChanged;

    public TradeService(PlayerState playerState, ItemsIdsService itemsIdsService, MailService mailService)
    {
        _playerState = playerState;
        _itemsIdsService = itemsIdsService;
        _mailService = mailService;

        _mailService.OnMailDataAdded += async (mail) => await HandleOnMailDataAdded(mail);
    }

    public async Task<List<Trade>> GetTrades(int countPerPage, int pageNumber = 0, int? albionServerId = null, bool showDeleted = false, int? locationId = null, TradeType? tradeType = null, TradeOperation? tradeOperation = null)
    {
        try
        {
            using (var db = new LocalContext())
            {
                var query = db.Trades.AsQueryable();

                if (albionServerId.HasValue)
                {
                    query = query.Where(x => x.AlbionServerId == albionServerId);
                }

                if (locationId.HasValue)
                {
                    query = query.Where(x => x.LocationId == locationId);
                }

                if (tradeOperation != null)
                {
                    query = query.Where(x => x.Operation == tradeOperation);
                }

                if (tradeType != null)
                {
                    query = query.Where(x => x.Type == tradeType);
                }

                if (!showDeleted)
                {
                    query = query.Where(x => !x.Deleted);
                }

                var result = await query.OrderByDescending(x => x.DateTime).AsNoTracking().Skip(countPerPage * pageNumber).Take(countPerPage).ToListAsync();

                SetTradeProperties(result);

                Log.Debug("Loaded {Count} trades", result.Count);

                return result;
            }
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return new List<Trade>();
        }
    }

    public async Task<List<int>> GetDistinctLocationIds(int? albionServerId = null)
    {
        try
        {
            using var db = new LocalContext();
            var query = db.Trades.Where(x => !x.Deleted);
            if (albionServerId.HasValue)
            {
                query = query.Where(x => x.AlbionServerId == albionServerId);
            }

            return await query.Select(x => x.LocationId).Distinct().ToListAsync();
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return new List<int>();
        }
    }

    public async Task<CleanupPreview> GetCleanupPreviewAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var db = new LocalContext();
            var totalCount = await db.Trades.CountAsync(x => !x.Deleted, cancellationToken);
            var options = new List<CleanupCountOption>();

            foreach (var threshold in CleanupThresholds.Create(DateTime.UtcNow))
            {
                var count = await db.Trades.CountAsync(
                    x => !x.Deleted && x.DateTime < threshold.CutoffUtc,
                    cancellationToken);
                options.Add(new CleanupCountOption(threshold.Label, threshold.CutoffUtc, count));
            }

            return new CleanupPreview(totalCount, options);
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return new CleanupPreview(0, []);
        }
    }

    public async Task<int> CleanupTradesOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        await LocalContext.DbWriteLock.WaitAsync(cancellationToken);
        try
        {
            await using var db = new LocalContext();
            var trades = await db.Trades
                .Where(x => !x.Deleted && x.DateTime < cutoffUtc)
                .ToListAsync(cancellationToken);

            foreach (var trade in trades)
            {
                trade.Deleted = true;
            }

            await db.SaveChangesAsync(cancellationToken);

            Log.Information("Cleaned up {Count} trades older than {CutoffUtc:O}", trades.Count, cutoffUtc);
            return trades.Count;
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return 0;
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    private async Task AddTradeToDb(Trade trade)
    {
        await LocalContext.DbWriteLock.WaitAsync();
        try
        {
            trade.HasPremium ??= _playerState.HasPremium;

            await using (var db = new LocalContext())
            {
                await db.Trades.AddAsync(trade);
                await db.SaveChangesAsync();

                SetTradeProperties(trade);

                OnTradeAdded?.Invoke(trade);

                Log.Debug("Added trade {TradeId}", trade.Id);
            }
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    public async Task DeleteTrade(Guid id)
    {
        await LocalContext.DbWriteLock.WaitAsync();
        try
        {
            await using (var db = new LocalContext())
            {
                var trade = await db.Trades.Where(x => x.Id == id).SingleOrDefaultAsync();

                if (trade == null) return;

                trade.Deleted = true;

                await db.SaveChangesAsync();

                Log.Debug("Deleted trade {TradeId}", id);
            }
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    public async Task<int> DeleteTradesAsync(IEnumerable<Guid> tradeIds, CancellationToken cancellationToken = default)
    {
        var ids = tradeIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return 0;
        }

        await LocalContext.DbWriteLock.WaitAsync(cancellationToken);
        try
        {
            await using var db = new LocalContext();
            var trades = await db.Trades
                .Where(x => !x.Deleted && ids.Contains(x.Id))
                .ToListAsync(cancellationToken);

            foreach (var trade in trades)
            {
                trade.Deleted = true;
            }

            await db.SaveChangesAsync(cancellationToken);

            Log.Information("Deleted {Count} selected trades", trades.Count);
            return trades.Count;
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return 0;
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    public async Task<int> UpdateTradeQualityLevelsAsync(IEnumerable<Guid> tradeIds, byte qualityLevel)
    {
        if (qualityLevel > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(qualityLevel), "Quality level must be between 0 and 5.");
        }

        var ids = tradeIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return 0;
        }

        await LocalContext.DbWriteLock.WaitAsync();
        try
        {
            await using var db = new LocalContext();
            var trades = await db.Trades
                .Where(x => ids.Contains(x.Id))
                .ToListAsync();

            foreach (var trade in trades)
            {
                trade.QualityLevel = qualityLevel;
            }

            await db.SaveChangesAsync();

            Log.Debug("Updated {Count} trade quality levels to {QualityLevel}", trades.Count, qualityLevel);
            return trades.Count;
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return 0;
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    public async Task<int> UpdateTradePremiumStatusAsync(
        IEnumerable<Guid> tradeIds,
        bool hasPremium,
        CancellationToken cancellationToken = default)
    {
        var ids = tradeIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return 0;
        }

        await LocalContext.DbWriteLock.WaitAsync(cancellationToken);
        try
        {
            await using var db = new LocalContext();
            var trades = await db.Trades
                .Where(x => !x.Deleted
                    && x.Operation == TradeOperation.Sell
                    && ids.Contains(x.Id))
                .ToListAsync(cancellationToken);

            foreach (var trade in trades)
            {
                trade.HasPremium = hasPremium;
            }

            await db.SaveChangesAsync(cancellationToken);

            Log.Debug(
                "Updated Premium status for {Count} sell trades to {HasPremium}",
                trades.Count,
                hasPremium);
            return trades.Count;
        }
        catch (Exception e)
        {
            Log.Error(e, e.Message);
            return 0;
        }
        finally
        {
            LocalContext.DbWriteLock.Release();
        }
    }

    public void AddMarketOrdersToCache(List<MarketOrder> orders)
    {
        if (orders == null || orders.Count == 0)
        {
            return;
        }

        foreach (var order in orders)
        {
            // Only accept orders that have a meaningful Id.
            if (order.Id == 0)
            {
                continue;
            }

            if (marketOrdersCache.TryAdd(order.Id, order))
            {
                orderInsertionOrder.Enqueue(order.Id);
            }
            else
            {
                // Update in place (price/amount can change), keep original insertion position.
                marketOrdersCache[order.Id] = order;
            }

            // Enforce capacity: evict the oldest-inserted entries (true FIFO).
            while (marketOrdersCache.Count > MarketOrdersCacheCapacity)
            {
                while (orderInsertionOrder.Count > 0)
                {
                    var oldest = orderInsertionOrder.Dequeue();
                    if (marketOrdersCache.TryRemove(oldest, out _))
                    {
                        break;
                    }
                }
                // If the insertion queue ran dry but we're still over cap, bail out to avoid an infinite loop.
                if (orderInsertionOrder.Count == 0)
                {
                    break;
                }
            }
        }

        Log.Debug("Added {Count} market orders to cache (total {Total})", orders.Count, marketOrdersCache.Count);
        OnMarketOrdersChanged?.Invoke();
    }

    /// <summary>
    /// Returns a snapshot copy of all market orders currently held in the cache.
    /// The returned list is detached from the internal cache, so callers may use it safely.
    /// </summary>
    public IReadOnlyList<MarketOrder> GetMarketOrdersSnapshot()
    {
        return marketOrdersCache.Values.ToList();
    }

    public MarketOrder? GetMarketOrderFromCache(ulong id)
    {
        if (!marketOrdersCache.TryGetValue(id, out var result))
        {
            Log.Verbose("Market order not found in cache: {OrderId}", id);
            return null;
        }

        Log.Verbose("Got market order from cache: {OrderId}", id);
        return result;
    }

    public void SetUnconfirmedTrade(Trade trade)
    {
        unconfirmedTrade = trade;
        Log.Debug("Set unconfirmed trade: {TradeId}", trade.Id);
    }

    public void ClearUnconfirmedTrade()
    {
        unconfirmedTrade = null;
        Log.Debug("Cleared unconfirmed trade");
    }

    public async Task ConfirmTrade()
    {
        if (unconfirmedTrade == null)
        {
            Log.Warning("No unconfirmed trade to confirm");
            return;
        }
        await AddTradeToDb(unconfirmedTrade);
        unconfirmedTrade = null;
        Log.Debug("Confirmed trade");
    }

    private async Task HandleOnMailDataAdded(AlbionMail mail)
    {
        var trade = new Trade(mail);
        await AddTradeToDb(trade);
        Log.Debug("Added trade from mail: {TradeId}", trade.Id);
    }

    private void SetTradeProperties(List<Trade> trades)
    {
        foreach (var trade in trades)
        {
            SetTradeProperties(trade);
        }
    }

    private void SetTradeProperties(Trade trade)
    {
        trade.Server = AlbionServers.Get(trade.AlbionServerId ?? 0);
        trade.Location = AlbionLocations.ResolveStoredLocation(trade.RawLocationId, trade.LocationId);
        trade.ItemName = _itemsIdsService.GetUsNameByUniqueName(trade.ItemId);
    }
}
