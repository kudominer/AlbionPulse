# 01_plan.md — Fix tận gốc "Quét chợ vẫn trống" (Round 2 sau khi user test thực tế)

**Ngày:** 2026-08-30 (21:30–21:45)
**Loại:** Fix sau khi user test lần 2 — Leader tự làm (logic rõ)
**Trạng thái:** ✅ Hoàn thành — build 0 Error

---

## 1. Triệu chứng
User quét được 5.000+ lệnh chợ (Tổng quan OK), nhưng tab "Quét chợ" vẫn **trống**.

## 2. Điều tra từ log (log-20260830.txt)
- Orders bắt được có `"LocationId":null` trong JSON gói tin (game KHÔNG gửi location).
- Handler `AuctionGetOffersResponseHandler`/`AuctionGetRequestsResponseHandler` gán
  `x.LocationId = playerState.Location.Id` — location **của nhân vật lúc lướt chợ**.
- Timeline log: ở **Caerleon Market** bắt `AuctionGetOffers` (lệnh bán), ở **Black Market**
  bắt `AuctionGetRequests` (lệnh mua, `BuyerName:"@BLACK_MARKET"`).
- Cache cũ cap 5000, evict `Keys.FirstOrDefault()` (ngẫu nhiên trên ConcurrentDictionary)
  → khi lướt hàng nghìn offers + requests, cache tràn và đá **ngẫu nhiên** → mất 1 phía.

## 3. 2 nguyên nhân gốc & giải pháp
### a) Default chiều arbitrage ngược dữ liệu bắt được
- Data: offers ở **Caerleon (3005)** = chợ MUA rẻ; requests ở **Black Market (3003)** = chợ BÁN đắt.
- App mặc định Mua=3003/Bán=3005 → filter chéo → rớt hết.
- Fix: đổi default Mua=**3005**/Bán=**3003** trong `UserSettings.cs`, `FlipProfitViewModel.cs`
  fallback, `MarketArbitrageService.Compute()` default args, và **`UserSettings.json`** đang lưu 3003/3005.

### b) Cache 5000 FIFO "đá nhau" + evict ngẫu nhiên
- Fix: cache cap **20000**; thêm `Queue<ulong> orderInsertionOrder` để evict **đúng lệnh cũ nhất**
  (true FIFO), giữ được cả offers + requests của phiên lướt 2 chợ.

## 4. File chạm
- `AlbionDataAvalonia/Settings/UserSettings.cs`
- `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`
- `AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs`
- `AlbionDataAvalonia/Network/Services/TradeService.cs`
- `%LocalAppData%\AFMDataClient\UserSettings.json` (không nằm trong repo)

## 5. Build & Compliance
- Build: 0 Error.
- Compliance: vẫn chỉ đọc cache thụ động, không gọi mạng, không upload.