# ➕ Kế hoạch — Tab "Quét chợ" (Market Scanner) trong Flip Maker

**Agent:** OMP (UI/UX)
**Ngày:** 2026-08-30
**Phạm vi:** `FlipProfitViewModel.cs`, `FlipProfitView.axaml`, `Localization/Strings.vi-VN.axaml` + `Strings.en-US.axaml`

---

## 1. Mục tiêu

Thêm **tab thứ 3 "Quét chợ / Market Scanner"** cạnh 2 tab Closed Flips / Open Flips trong tab Flip Maker.
Tab này hiển thị danh sách **cơ hội arbitrage cross-market** (mua rẻ ở 1 chợ — bán đắt ở 1 chợ khác)
kiểu `albionfreemarket.com/flipper`, với chức năng **lọc theo cặp chợ**, **sắp xếp theo Lợi nhuận / ROI %**,
**tự động cập nhật** khi dữ liệu market mới về và **nút 🔄 Refresh** thủ công.

## 2. Ràng buộc & Nguyên tắc (đọc từ `docs/handoff/AGENT_OMP.md` + `docs/compliance.md`)

- ⛔ **KHÔNG bật lại upload/Post/Put** — chỉ **HIỂN THỊ** dữ liệu (compliance).
- ✅ KHÔNG phá logic Closed/Open Flips hiện có.
- 🔗 **Phụ thuộc data (Agy):** tab bind vào `MarketArbitrageService` + model `ArbitrageOpportunity`
  (Agy xây song song). Code của OMP theo **đúng spec tên thuộc tính**; nếu chưa merge Agy,
  build có thể lỗi tạm thời — đó là dự kiến, không phải bug của UI.

## 3. Chi tiết thay đổi

### a) `ViewModels/FlipProfitViewModel.cs`
- Thêm `_marketArbitrageService` (DI) + `using AlbionDataAvalonia.Locations(.Models)`.
- Thêm `IsScannerTabSelected` (+ `SelectScannerTab`), `IsOpenTabSelected` (computed 3-tab).
- `ObservableCollection<ArbitrageOpportunity> Opportunities` + `HasScannerData` + summary
  (`TotalOpportunities`, `BestNetProfitSilver`, `AvgRoiPercent`).
- Bộ lọc location: `BuyLocationOptions`/`SellLocationOptions` (tên thân thiện từ
  `AlbionLocations.GetMarketLocations()`), `SelectedBuyLocation`/`SelectedSellLocation` → lưu
  `UserSettings.FlipBuyMarketLocationId`/`FlipSellMarketLocationId` + reload.
- Sort: `SortModeOptions = ["Lợi nhuận", "ROI %"]`, `SelectedSortMode`.
- `[RelayCommand] RefreshScanner` → `LoadScannerAsync()` (gọi `Compute(buyId, sellId)`, sort theo mode).
- `LoadScannerAsync()`: chạy trên UI thread, gán `Opportunities`, ánh xạ tên chợ → `IdInt`.
- Subscribe `_tradeService.OnMarketOrdersChanged` → auto reload (giống `OnTradeAdded`).
- Giữ nguyên `OnTradeAdded`/`LoadFlipsAsync`/tab Closed/Open.

### b) `Views/FlipProfitView.axaml`
- Thêm nút tab thứ 3 (style `TabBtn`/`TabBtn.Active`); đổi nút Open sang `IsOpenTabSelected`
  (để không bị Active nhầm khi tab Scanner mở); đổi grid Open sang `IsOpenTabSelected`.
- Thêm `Grid IsVisible="{Binding IsScannerTabSelected}"` chứa:
  - **Metric cards** (Tổng cơ hội / Lợi nhuận tốt nhất / ROI TB).
  - **Filter row** (ComboBox Mua / Bán / Sắp xếp + nút 🔄 Refresh).
  - **DataGrid** cột: Item (image + name), Quality, Buy Location, Sell Location, Buy Price,
    Sell Price, Net Profit (green, signed), ROI % (gold), Amount.
  - **Empty state** riêng (`Flip_NoDataScanner`).

### c) Localization `Strings.vi-VN.axaml` + `Strings.en-US.axaml`
Thêm key theo format `Flip_*`: `Flip_ScannerTab`, `Flip_ScannerDesc`,
`Flip_TotalOpportunities`, `Flip_BestNetProfit`, `Flip_SortBy`, `Flip_ScannerRefresh`,
`Flip_NoDataScanner`. (Tái sử dụng `Flip_BuyLocation`, `Flip_SellLocation`, `Flip_BuyPrice`,
`Flip_SellPrice`, `Flip_NetProfitColumn`, `Flip_ROIColumn`, `Flip_Amount`, `Flip_AvgROI`,
`Common_Item`, `Common_Quality`.)

## 4. Kiểm tra & bàn giao

- Build: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` — cố gắng 0 Error.
  Nếu lỗi do chưa merge Agy (`ArbitrageOpportunity`, `MarketArbitrageService`,
  `OnMarketOrdersChanged`, `FlipBuy/SellMarketLocationId`) → báo cáo là lỗi phụ thuộc dự kiến.
- Tạo 3 file báo cáo trong thư mục này. KHÔNG ghi timeline.
- Commit tiếng Việt trên nhánh `feature/agent-omp` (worktree `albionpulse-wt-omp`).
