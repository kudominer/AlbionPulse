# ✅ Task — Tab "Quét chợ" (Market Scanner) trong Flip Maker

**Agent:** OMP (UI/UX) · **Ngày:** 2026-08-30 · **Trạng thái:** Hoàn thành (chờ merge data của Agy)

---

## Checklist

### 1) ViewModel — `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`
- [x] Thêm `_marketArbitrageService` field + tham số constructor (DI).
- [x] `using AlbionDataAvalonia.Locations;` + `using AlbionDataAvalonia.Locations.Models;`.
- [x] `IsScannerTabSelected` (mặc định false) + `[RelayCommand] SelectScannerTab`.
- [x] `IsOpenTabSelected` (computed 3-tab: `!IsClosedTabSelected && !IsScannerTabSelected`).
- [x] `ObservableCollection<ArbitrageOpportunity> Opportunities` + `HasScannerData`.
- [x] Summary: `TotalOpportunities`, `BestNetProfitSilver`, `AvgRoiPercent` (+ raise OnPropertyChanged).
- [x] `BuyLocationOptions` / `SellLocationOptions` từ `AlbionLocations.GetMarketLocations()` + map về `IdInt`.
- [x] `SelectedBuyLocation`/`SelectedSellLocation` → lưu `UserSettings.FlipBuy/SellMarketLocationId` + reload.
- [x] `SortModeOptions = ["Lợi nhuận", "ROI %"]`, `SelectedSortMode`.
- [x] `[RelayCommand] RefreshScanner` → `LoadScannerAsync()`.
- [x] `LoadScannerAsync()`: gọi `_marketArbitrageService.Compute(buyId, sellId)`, sort theo mode, gán `Opportunities` trên UI thread.
- [x] Subscribe `_tradeService.OnMarketOrdersChanged` → auto reload.
- [x] KHÔNG phá `OnTradeAdded`/`LoadFlipsAsync`/tab Closed/Open.

### 2) View — `AlbionDataAvalonia/Views/FlipProfitView.axaml`
- [x] Nút tab thứ 3 (style `TabBtn`/`TabBtn.Active`) cạnh 2 nút hiện có.
- [x] Đổi nút + grid Open sang `IsOpenTabSelected` (tránh Active nhầm khi mở Scanner).
- [x] Grid Scanner: metric cards + filter row (Buy/Sell/Sort ComboBox + 🔄 Refresh).
- [x] DataGrid scanner cột: Item (image+name, `LazyItemImage`), Quality, Buy/Sell Location, Buy/Sell Price (`CurrencyConverter`), Net Profit (green, signed), ROI % (gold), Amount.
- [x] Empty state riêng (`Flip_NoDataScanner`).

### 3) Localization
- [x] `Strings.vi-VN.axaml`: `Flip_ScannerTab`, `Flip_ScannerDesc`, `Flip_TotalOpportunities`, `Flip_BestNetProfit`, `Flip_SortBy`, `Flip_ScannerRefresh`, `Flip_NoDataScanner`.
- [x] `Strings.en-US.axaml`: tương ứng bản tiếng Anh.

### 4) Không chạm (đúng phạm vi nghiêm cấm)
- [x] KHÔNG đụng `TradeService.cs`, `ArbitrageOpportunity.cs`, `MarketArbitrageService.cs`, `UserSettings.cs`, `App.axaml.cs`.
- [x] KHÔNG đụng `docs/timeline.md`, `docs/handoff/**`.
- [x] KHÔNG bật lại upload (chỉ hiển thị).

---

## Phụ thuộc cần merge từ AGY (để build 0 Error)
1. `ArbitrageOpportunity` (model) — `AlbionDataAvalonia/Network/Models/ArbitrageOpportunity.cs`.
2. `MarketArbitrageService` (+ DI `AddSingleton`) — `AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs`.
3. `TradeService.OnMarketOrdersChanged` event.
4. `UserSettings.FlipBuyMarketLocationId` / `FlipSellMarketLocationId`.
