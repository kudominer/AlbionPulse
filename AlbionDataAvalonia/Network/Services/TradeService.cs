using AlbionDataAvalonia.DB;
using AlbionDataAvalonia.Items.Services;
using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.State;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services;

public class TradeService : IDisposable
{
    private readonly PlayerState _playerState;
    private readonly ItemsIdsService _itemsIdsService;
    private readonly MailService _mailService;

    // Market order cache keyed by MarketOrder.Id, synchronized via _marketCacheLock so
    // the dictionary, FIFO queue, and O(1) offer/request counters always stay consistent
    // under concurrent packet bursts. Cap 20000 keeps both Caerleon offers and Black Market
    // requests in memory together.
    private const int MarketOrdersCacheCapacity = 20000;
    public static readonly TimeSpan DefaultMarketOrderTtl = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan CacheAutoSaveDebounce = TimeSpan.FromSeconds(15);

    private readonly object _marketCacheLock = new();
    private readonly Dictionary<ulong, MarketOrder> marketOrdersCache = new();
    private readonly Queue<ulong> orderInsertionOrder = new();
    private int _cachedOfferCount;
    private int _cachedRequestCount;

    private readonly object _cacheSaveLock = new();
    private readonly object _autoSaveTimerLock = new();
    private Timer? _cacheAutoSaveTimer;
    private volatile bool _cacheDirty;
    private bool _disposed;

    private static string MarketOrdersCachePath => Path.Combine(AppData.DataDirectoryPath, "market-orders-cache.json");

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

        int totalCount;
        bool changed = false;
        var nowUtc = DateTime.UtcNow;

        lock (_marketCacheLock)
        {
            foreach (var order in orders)
            {
                // Only accept orders that have a meaningful Id.
                if (order.Id == 0)
                {
                    continue;
                }

                if (order.CapturedAtUtc == default)
                {
                    order.CapturedAtUtc = nowUtc;
                }

                if (marketOrdersCache.TryGetValue(order.Id, out var existing))
                {
                    if (existing.AuctionType != order.AuctionType)
                    {
                        DecrementTypeCounterLocked(existing.AuctionType);
                        IncrementTypeCounterLocked(order.AuctionType);
                    }
                    marketOrdersCache[order.Id] = order;
                }
                else
                {
                    marketOrdersCache[order.Id] = order;
                    orderInsertionOrder.Enqueue(order.Id);
                    IncrementTypeCounterLocked(order.AuctionType);
                }

                changed = true;

                // Enforce capacity: evict the oldest-inserted entries (true FIFO).
                while (marketOrdersCache.Count > MarketOrdersCacheCapacity)
                {
                    while (orderInsertionOrder.Count > 0)
                    {
                        var oldest = orderInsertionOrder.Dequeue();
                        if (marketOrdersCache.Remove(oldest, out var removed))
                        {
                            DecrementTypeCounterLocked(removed.AuctionType);
                            break;
                        }
                    }

                    if (orderInsertionOrder.Count == 0)
                    {
                        break;
                    }
                }
            }

            totalCount = marketOrdersCache.Count;
        }

        if (!changed)
        {
            return;
        }

        _cacheDirty = true;
        ScheduleCacheAutoSave();
        Log.Debug("Added {Count} market orders to cache (total {Total})", orders.Count, totalCount);
        OnMarketOrdersChanged?.Invoke();
    }

    /// <summary>
    /// Returns O(1) counts of cached offers, requests, and total market orders without copying the cache.
    /// </summary>
    public (int Offers, int Requests, int Total) GetMarketOrderStats()
    {
        lock (_marketCacheLock)
        {
            return (_cachedOfferCount, _cachedRequestCount, marketOrdersCache.Count);
        }
    }

    /// <summary>
    /// Returns a detached snapshot of market orders currently held in the cache,
    /// optionally pruning expired entries and filtering by server.
    /// </summary>
    public IReadOnlyList<MarketOrder> GetMarketOrdersSnapshot(TimeSpan? maxAge = null, int? serverId = null)
    {
        lock (_marketCacheLock)
        {
            if (maxAge.HasValue && maxAge.Value > TimeSpan.Zero)
            {
                PruneExpiredLocked(DateTime.UtcNow - maxAge.Value);
            }

            if (marketOrdersCache.Count == 0)
            {
                return Array.Empty<MarketOrder>();
            }

            var result = new List<MarketOrder>(marketOrdersCache.Count);
            foreach (var order in marketOrdersCache.Values)
            {
                if (serverId.HasValue && order.ServerId.HasValue && order.ServerId.Value != serverId.Value)
                {
                    continue;
                }
                result.Add(order);
            }

            return result;
        }
    }

    public MarketOrder? GetMarketOrderFromCache(ulong id)
    {
        MarketOrder? result;
        lock (_marketCacheLock)
        {
            marketOrdersCache.TryGetValue(id, out result);
        }

        if (result == null)
        {
            Log.Verbose("Market order not found in cache: {OrderId}", id);
            return null;
        }

        Log.Verbose("Got market order from cache: {OrderId}", id);
        return result;
    }

    /// <summary>
    /// Restores non-expired passively-captured market orders from local disk on startup.
    /// </summary>
    public async Task LoadMarketOrdersCacheAsync(TimeSpan? maxAge = null)
    {
        var path = MarketOrdersCachePath;
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            List<MarketOrder>? persisted;
            await using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true))
            {
                persisted = await JsonSerializer.DeserializeAsync<List<MarketOrder>>(stream);
            }

            if (persisted == null || persisted.Count == 0)
            {
                return;
            }

            var cutoffUtc = DateTime.UtcNow - (maxAge ?? DefaultMarketOrderTtl);
            var validOrders = persisted
                .Where(o => o != null && o.Id != 0 && o.CapturedAtUtc >= cutoffUtc)
                .OrderBy(o => o.CapturedAtUtc)
                .ToList();

            if (validOrders.Count == 0)
            {
                return;
            }

            int restoredCount = 0;
            lock (_marketCacheLock)
            {
                foreach (var order in validOrders)
                {
                    if (marketOrdersCache.ContainsKey(order.Id))
                    {
                        continue;
                    }

                    marketOrdersCache[order.Id] = order;
                    orderInsertionOrder.Enqueue(order.Id);
                    IncrementTypeCounterLocked(order.AuctionType);
                    restoredCount++;

                    while (marketOrdersCache.Count > MarketOrdersCacheCapacity)
                    {
                        while (orderInsertionOrder.Count > 0)
                        {
                            var oldest = orderInsertionOrder.Dequeue();
                            if (marketOrdersCache.Remove(oldest, out var removed))
                            {
                                DecrementTypeCounterLocked(removed.AuctionType);
                                break;
                            }
                        }

                        if (orderInsertionOrder.Count == 0)
                        {
                            break;
                        }
                    }
                }
            }

            if (restoredCount > 0)
            {
                Log.Information("Restored {Count} cached market orders from local snapshot", restoredCount);
                OnMarketOrdersChanged?.Invoke();
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to load persisted market order cache from {Path}", path);
        }
    }

    /// <summary>
    /// Atomically persists non-expired market orders to local disk (100% local, no network).
    /// </summary>
    public void SaveMarketOrdersCache()
    {
        lock (_cacheSaveLock)
        {
            if (!_cacheDirty)
            {
                return;
            }

            List<MarketOrder> snapshot;
            var cutoffUtc = DateTime.UtcNow - DefaultMarketOrderTtl;
            lock (_marketCacheLock)
            {
                PruneExpiredLocked(cutoffUtc);
                snapshot = marketOrdersCache.Values.ToList();
            }

            try
            {
                var path = MarketOrdersCachePath;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var tempPath = path + ".tmp";
                using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    JsonSerializer.Serialize(stream, snapshot);
                }

                File.Move(tempPath, path, overwrite: true);
                _cacheDirty = false;
                Log.Debug("Persisted {Count} market orders to local cache snapshot", snapshot.Count);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to save market order cache snapshot");
            }
        }
    }

    private void ScheduleCacheAutoSave()
    {
        lock (_autoSaveTimerLock)
        {
            if (_disposed)
            {
                return;
            }

            _cacheAutoSaveTimer ??= new Timer(_ => SaveMarketOrdersCache(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _cacheAutoSaveTimer.Change(CacheAutoSaveDebounce, Timeout.InfiniteTimeSpan);
        }
    }

    private void PruneExpiredLocked(DateTime cutoffUtc)
    {
        if (marketOrdersCache.Count == 0)
        {
            return;
        }

        List<ulong>? expiredIds = null;
        foreach (var kv in marketOrdersCache)
        {
            if (kv.Value.CapturedAtUtc != default && kv.Value.CapturedAtUtc < cutoffUtc)
            {
                expiredIds ??= new List<ulong>();
                expiredIds.Add(kv.Key);
            }
        }

        if (expiredIds == null)
        {
            return;
        }

        foreach (var id in expiredIds)
        {
            if (marketOrdersCache.Remove(id, out var removed))
            {
                DecrementTypeCounterLocked(removed.AuctionType);
            }
        }

        if (orderInsertionOrder.Count > MarketOrdersCacheCapacity * 2)
        {
            var remaining = orderInsertionOrder.Where(id => marketOrdersCache.ContainsKey(id)).ToList();
            orderInsertionOrder.Clear();
            foreach (var id in remaining)
            {
                orderInsertionOrder.Enqueue(id);
            }
        }

        _cacheDirty = true;
    }

    private void IncrementTypeCounterLocked(AuctionType type)
    {
        if (type == AuctionType.offer)
        {
            _cachedOfferCount++;
        }
        else if (type == AuctionType.request)
        {
            _cachedRequestCount++;
        }
    }

    private void DecrementTypeCounterLocked(AuctionType type)
    {
        if (type == AuctionType.offer)
        {
            _cachedOfferCount = Math.Max(0, _cachedOfferCount - 1);
        }
        else if (type == AuctionType.request)
        {
            _cachedRequestCount = Math.Max(0, _cachedRequestCount - 1);
        }
    }

    public void Dispose()
    {
        lock (_autoSaveTimerLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cacheAutoSaveTimer?.Dispose();
            _cacheAutoSaveTimer = null;
        }

        SaveMarketOrdersCache();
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
