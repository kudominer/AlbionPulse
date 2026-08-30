# 02_task.md — Nhiệm vụ chi tiết

**Agent:** AGY
**Ngày:** 2026-08-30

## Bối cảnh

Người dùng muốn một bảng chợ giao dịch kiểu `albionfreemarket.com/flipper`:
- Load Buy Order (`AuctionType.request`) và Sell Order (`AuctionType.offer`) bắt được thụ động.
- So sánh chênh lệch giữa 2 món đồ giống nhau ở 2 nơi (cross-market). Ví dụ: mua giá rẻ ở Black Market, bán giá cao ở Caerleon Market.
- Liệt kê cơ hội lợi nhuận cao nhất, sắp theo lợi nhuận tuyệt đối và ROI %.

## Việc phải làm

### a) TradeService.cs
- `public event Action? OnMarketOrdersChanged;` — kích hoạt sau mỗi batch ghi.
- `public IReadOnlyList<MarketOrder> GetMarketOrdersSnapshot()` — bản sao toàn bộ cache (không lộ tham chiếu nội bộ).
- Nâng cap 500 → 5000; dùng `ConcurrentDictionary<ulong, MarketOrder>` keyed theo `Id` (tránh trùng + snapshot nhanh).
- Giữ nguyên `AddMarketOrdersToCache(List<MarketOrder>)` và `GetMarketOrderFromCache(ulong)`.

### b) ArbitrageOpportunity.cs (MỚI)
ItemId, ItemName, QualityLevel, EnchantmentLevel, Amount,
BuyLocationId, BuyLocationName, SellLocationId, SellLocationName,
BuyUnitSilver, SellUnitSilver, NetProfitSilver, RoiPercent.

### c) MarketArbitrageService.cs (MỚI)
- Constructor: `(TradeService, ItemsIdsService)`.
- `Compute(int buy = 3003, int sell = 3005)`:
  - Group theo `(ItemTypeId, QualityLevel, EnchantmentLevel)`.
  - SellPrice = offer thấp nhất tại sell market; BuyPrice = request cao nhất tại buy market.
  - `NetProfit = (BuyPrice - SellPrice) - SellPrice*0.065`.
  - `RoiPercent = NetProfit/SellPrice*100`.
  - Giữ `NetProfit > 0`; kèm `Amount`; sắp giảm dần theo NetProfitSilver.
  - Map `LocationId` thô bằng `AlbionLocations.ResolveMarketLocationId(order.LocationId)`.
  - Tên item bằng `itemsIdsService.GetUsNameByUniqueName`; tên chợ bằng `AlbionLocations.Get`.
  - KHÔNG gọi mạng.

### d) UserSettings.cs
- `FlipBuyMarketLocationId = 3003`, `FlipSellMarketLocationId = 3005`.
- KHÔNG chạm `UploadSpecsToAfm`.

### e) App.axaml.cs
- `collection.AddSingleton<MarketArbitrageService>();`

## Đã hoàn thành
- [x] TradeService.cs
- [x] ArbitrageOpportunity.cs
- [x] MarketArbitrageService.cs
- [x] UserSettings.cs
- [x] App.axaml.cs
- [x] Build 0 Error
- [x] Tài liệu + commit
