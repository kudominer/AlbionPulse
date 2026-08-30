# 01_plan.md — Fix Flip "Quét chợ" đúng chiều + Dashboard thành chỉ số Market offline

**Ngày:** 2026-08-30
**Loại:** Fix sau khi user kiểm thử thực tế (Leader tự làm — phạm vi nhỏ/logic rõ)
**Trạng thái:** ✅ Hoàn thành — build 0 Error — **chưa commit/push** (chờ Leader + user chốt)

---

## 1. Vấn đề user báo cáo
1. Giá quét market chưa hiện trên tab "Quét chợ" của Flip Maker (bảng trống dù dữ liệu chợ đầy đủ).
2. Tab "Tổng quan" (Dashboard) vẫn hiện "fail".

## 2. Nguyên nhân gốc
### Vấn đề 1 — Đảo ngược chiều arbitrage
`MarketArbitrageService.Compute()`:
- Ở chợ MUA lại lấy lệnh **mua (request) đắt nhất** (`> buyUnitPrice`).
- Ở chợ BÁN lại lấy lệnh **bán (offer) rẻ nhất** (`< sellUnitPrice`).
→ "Mua mắc, bán rẻ" → NetProfit hầu như luôn ≤ 0 → bảng trống.
Log xác nhận dữ liệu về đầy đủ: `Added N market orders to cache`.

### Vấn đề 2 — Thống kê upload tàn dư từ Vòng 2
Vòng 2 tắt upload (no-op trả `Failed`). Các ô "Thành công/Thất bại/Hàng đợi/Tác vụ chạy"
trên Dashboard tăng "Fail" vô hạn khi lướt chợ → người dùng thấy "fail" khi upload đã tắt.

## 3. Giải pháp (tuân thủ Compliance — chỉ đọc cache, không gọi mạng)
### a) MarketArbitrageService.cs — sửa chiều cho đúng mô hình AFM flipper
- Chợ MUA: lấy **offer thấp nhất** (giá trả để mua).
- Chợ BÁN: lấy **request cao nhất** (giá nhận khi bán).
- `NetProfit = (Sell − Buy) − Sell × 6.5%`; `ROI = NetProfit / Buy × 100%`; giữ `NetProfit > 0`.

### b) MainViewModel.cs — thêm chỉ số Market offline
- Thêm `_tradeService` (DI) + subscribe `OnMarketOrdersChanged`.
- `RefreshMarketOrderStats()`: đếm offer/request/tổng từ `GetMarketOrdersSnapshot()`.
- Property `MarketOrderOfferCount`, `MarketOrderRequestCount`, `MarketOrderTotalCount`,
  `IsCapturingMarketData` (total > 0).

### c) DashboardView.axaml — thay thống kê upload bằng Thống kê Market offline
- Bỏ 2 khu "Public Data / Private Data" + 2 ô "Queue/Running".
- Thay bằng thẻ: **Lệnh bán (Offers), Lệnh mua (Requests), Tổng lệnh cache, EMV**.
- Đèn xanh/đỏ theo `IsCapturingMarketData`; dòng chờ game khi chưa có dữ liệu.

### d) Localization
- vi-VN + en-US: thêm `Dashboard_MarketOrdersCaptured`, `Dashboard_TotalOrders`, `Dashboard_Capturing`.

## 4. File chạm
- `AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs`
- `AlbionDataAvalonia/ViewModels/MainViewModel.cs`
- `AlbionDataAvalonia/Views/DashboardView.axaml`
- `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml`
- `AlbionDataAvalonia/Localization/Strings.en-US.axaml`
- `docs/timeline.md`, `docs/features.md`

## 5. Build & Compliance
- Build: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` → **0 Error**.
- Compliance: không thêm Post/Put/upload; chỉ đọc `GetMarketOrdersSnapshot()` + `ItemEstimatedMarketValueService` (bộ nhớ cục bộ).