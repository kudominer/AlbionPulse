# 03_walkthrough.md — Diễn giải kỹ thuật

**Agent:** AGY
**Ngày:** 2026-08-30

## 1. TradeService.cs — bộ nhớ market order mở rộng

**Trước:** `private readonly Queue<MarketOrder> marketOrdersCache = new Queue<MarketOrder>();` — FIFO cap 500, lookup tuyến tính.

**Sau:** `ConcurrentDictionary<ulong, MarketOrder>` keyed theo `MarketOrder.Id`:

- `marketOrdersCache.AddOrUpdate(order.Id, order, (key, existing) => order)` — thêm mới hoặc cập nhật, không trùng.
- `GetMarketOrdersSnapshot()` → `marketOrdersCache.Values.ToList()` — trả bản sao tách rời, an toàn cho consumer.
- `GetMarketOrderFromCache(ulong id)` → `TryGetValue` (O(1) thay vì duyệt Queue).
- Khi vượt `MarketOrdersCacheCapacity = 5000`, evict lần lượt các key để giữ dung lượng.
- Sau mỗi batch: `OnMarketOrdersChanged?.Invoke()` để ViewModel/UI refresh khi có dữ liệu mới.

Chữ ký `AddMarketOrdersToCache(List<MarketOrder>)` và `GetMarketOrderFromCache(ulong)` **giữ nguyên**
nên các handler hiện tại (`AuctionGetOffersResponseHandler`, `AuctionGetRequestsResponseHandler`) vẫn biên dịch bình thường.

## 2. ArbitrageOpportunity.cs — model kết quả

POCO thuần, 13 property từ `ItemId` đến `RoiPercent`, dùng cho binding của tab Flip Maker.

## 3. MarketArbitrageService.cs — thuật toán arbitrage

```
snapshot = tradeService.GetMarketOrdersSnapshot()
groups = snapshot.GroupBy(o => (o.ItemTypeId, o.QualityLevel, o.EnchantmentLevel))

for group in groups:
    for order in group:
        marketId = AlbionLocations.ResolveMarketLocationId(order.LocationId)
        if order.AuctionType == offer && marketId == sellMarket:
            sellPrice = min(UnitPriceSilver)   # thấp nhất
        elif order.AuctionType == request && marketId == buyMarket:
            buyPrice = max(UnitPriceSilver)    # cao nhất

    if sellPrice == null or buyPrice == null or sellPrice == 0: continue

    netProfit = (buyPrice - sellPrice) - (long)(sellPrice * 0.065)
    if netProfit <= 0: continue
    roi = (double)netProfit / sellPrice * 100

    add ArbitrageOpportunity(...)

return sorted by NetProfitSilver descending
```

Điểm mấu chốt:
- Phân biệt chợ bằng `AlbionLocations.ResolveMarketLocationId` (ánh xạ LocationId thô → market id, ví dụ `BLACK_MARKET` → 3003, `-Auction2` → strip, portal → thành phố). Đảm bảo so sánh đúng với buy/sell id.
- Tên chợ: `AlbionLocations.Get(marketId.ToString())?.FriendlyName` (Black Market, Caerleon Market...).
- Tên item: `itemsIdsService.GetUsNameByUniqueName(group.Key.ItemTypeId)`.
- **Phi mạng hoàn toàn** — chỉ tính trên bộ nhớ đã capture thụ động.

## 4. UserSettings.cs

2 thuộc tính mới, mặc định Black Market (3003) mua, Caerleon Market (3005) bán.
`UploadSpecsToAfm` KHÔNG bị đụng tới (giữ hard-lock `get => false`).

## 5. App.axaml.cs

`collection.AddSingleton<MarketArbitrageService>();` — kế singleton khác, dùng chung `TradeService`/`ItemsIdsService`.

## 6. Kết quả build

```
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
→ 0 Error(s)
```
(Cảnh báo còn lại là pre-existing, không phải từ thay đổi này.)

## 7. Compliance check

Không thêm bất kỳ `Post`/`Put`/upload nào. `MarketArbitrageService` thuần đọc bộ nhớ trong tiến trình.
Không inject/auto-click/đọc bộ nhớ game. Tuân thủ `docs/compliance.md`.
