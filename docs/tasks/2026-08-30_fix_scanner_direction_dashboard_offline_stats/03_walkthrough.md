# 03_walkthrough.md — Diễn giải kỹ thuật fix

**Ngày:** 2026-08-30

## 1. MarketArbitrageService.cs
Trước (lỗi):
```csharp
// chợ BÁN: lấy offer THẤP nhất   → "bán rẻ nhất"
if (... order.AuctionType == offer && marketId == sellMarketLocationId) { if (<) ... }
// chợ MUA: lấy request CAO nhất   → "mua đắt nhất"
if (... order.AuctionType == request && marketId == buyMarketLocationId) { if (>) ... }
```
Sau (đúng AFM flipper):
```csharp
// chợ MUA: lấy offer THẤP nhất  (giá trả khi mua)
if (... order.AuctionType == offer && marketId == buyMarketLocationId) { if (<) ... }
// chợ BÁN: lấy request CAO nhất (giá nhận khi bán)
if (... order.AuctionType == request && marketId == sellMarketLocationId) { if (>) ... }
```
- `netProfit = (sell − buy) − sell*0.065`
- `roi = netProfit / buy * 100`
- Đảm bảo `buy != 0`; chỉ giữ `netProfit > 0`.

## 2. MainViewModel.cs
- Constructor nhận thêm `TradeService tradeService` (DI: `AddSingleton<TradeService>` đã có).
- `_tradeService.OnMarketOrdersChanged += OnMarketOrdersChangedForStats;` + `RefreshMarketOrderStats()` lúc khởi tạo.
- `RefreshMarketOrderStats()`:
  - `MarketOrderOfferCount = snapshot.Where(offer).Count()`
  - `MarketOrderRequestCount = snapshot.Where(request).Count()`
  - `MarketOrderTotalCount = snapshot.Count`
  - Đảm bảo chạy trên UI thread (Dispatcher).

## 3. DashboardView.axaml
- Bỏ: QUEUE LINE (2 ô Queue/Running + 2 đèn), PUBLIC DATA LINE, PRIVATE DATA LINE.
- Thêm: MARKET DATA LINE (2 ô Offer/Request + 2 đèn theo `IsCapturingMarketData`) + THỐNG KÊ MARKET OFFLINE (4 thẻ).
- Giữ `ShowDataUi` làm điều kiện hiển thị; thêm dòng chờ game khi `!IsCapturingMarketData`.

## 4. Build
`dotnet build -c Debug AlbionDataAvalonia.sln` → **0 Error**.

## 5. Compliance
- Không thêm bất kỳ `Post/Put`/upload. `GetMarketOrdersSnapshot()` chỉ đọc cache bộ nhớ đã capture thụ động.
- `ItemEstimatedMarketValueService` đếm từ bộ nhớ (đã có sẵn). ✅