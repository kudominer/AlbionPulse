# 03_walkthrough.md — Tổng kết kỹ thuật fix Round 2

**Ngày:** 2026-08-30

## 1. Chẩn đoán (đọc log thực tế)
- `"LocationId":null` trong mọi response chợ → location phải suy ra từ `playerState.Location`.
- Timeline: Caerleon → `AuctionGetOffers` (offers), Black Market → `AuctionGetRequests` (requests).
- `UserSettings.json` lưu 3003/3005 → app dùng cấu hình cũ, không theo default mới.

## 2. Sửa đổi
### UserSettings.cs / FlipProfitViewModel.cs / MarketArbitrageService.cs
- Default + fallback + `Compute()` mặc định: `FlipBuyMarketLocationId = 3005`,
  `FlipSellMarketLocationId = 3003`.

### TradeService.cs
- `MarketOrdersCacheCapacity = 20000`.
- Thêm `Queue<ulong> orderInsertionOrder`; `TryAdd` → enqueue; update → giữ vị trí;
  evict = dequeue oldest + `TryRemove`.
- Thay evict `Keys.FirstOrDefault()` (ngẫu nhiên) → FIFO thật.

## 3. File ngoài repo
- `%LocalAppData%\AFMDataClient\UserSettings.json`: đổi
  `"FlipBuyMarketLocationId":3003,"FlipSellMarketLocationId":3005`
  → `3005 / 3003`.

## 4. Build
`dotnet build -c Debug AlbionDataAvalonia.sln` → **0 Error**.

## 5. Compliance
- Không thêm Post/Put/upload. Chỉ đọc cache + tăng dung lượng bộ nhớ cục bộ. ✅