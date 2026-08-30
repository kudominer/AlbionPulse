# 🤖 Lệnh cho AGENT OMP — Tầng UI/UX

**Vai trò:** Agent UI/UX.
**Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-omp` — nhánh `feature/agent-omp`.
**Ngày:** 2026-08-30

---

## 1. Nhiệm vụ (Task)

Thêm một **tab mới "Chợ / Scanner"** vào Tab Flip Maker — hiển thị bảng chợ giao dịch cross-market (arbitrage mua/bán) kiểu `albionfreemarket.com/flipper`.

### Bối cảnh người dùng
- Giữ nguyên TAB "Closed Flips" và "Open Flips" hiện có (dựa trên lịch sử giao dịch của user) — **KHÔNG phá**.
- Thêm **tab thứ 3**: danh sách cơ hội arbitrage — mua giá rẻ ở 1 market (vd Black Market), bán giá cao ở 1 market khác (vd Caerleon Market).
- Cập nhật: **cả tự động** khi dữ liệu market mới về **lẫn nút 🔄 Refresh** thủ công.
- Sắp xếp theo **cả Lợi nhuận tuyệt đối lẫn ROI %** (user chọn qua ComboBox).

### Ràng buộc TUYỆT ĐỐI
- ⛔ KHÔNG bật lại upload/Post/Put. Chỉ hiển thị dữ liệu.
- ✅ Dữ liệu nguồn: đã có sẵn từ service `MarketArbitrageService` (Agent Agy xây) — **bạn KHÔNG cần xử lý data**, chỉ bind UI.

> **Ghi chú phụ thuộc:** Tab mới sẽ bind vào `MarketArbitrageService` + model `ArbitrageOpportunity` do **Agy** xây song song. Bạn code ViewModel/View dựa theo **đúng tên thuộc tính** trong spec bên dưới (Agy tuân theo cùng spec nên sẽ khớp). Build có thể lỗi tạm thời nếu chưa merge Agy — đó là OK; mục tiêu là code XAML/VM mạch lạc.

---

## 2. Việc cụ thể của OMP (chỉ các file này — file-scope boundary)

### a) `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`
- **Không phá** logic Closed/Open Flips hiện có.
- Thêm thuộc tính điều khiển tab thứ 3: `IsScannerTabSelected` (mặc định false), `[RelayCommand] SelectScannerTab`.
- Thêm `[ObservableProperty] ObservableCollection<ArbitrageOpportunity> opportunities = [];` và `bool hasScannerData => Opportunities.Count > 0`.
- Thêm bộ lọc location:
  - `[ObservableProperty] ObservableCollection<string> buyLocationOptions`, `sellLocationOptions` — populate từ `AlbionLocations.GetMarketLocations()` (tên hiển thị, vd "Black Market", "Caerleon Market").
  - `[ObservableProperty] string selectedBuyLocation`, `selectedSellLocation` — khi đổi → lưu `UserSettings` (`FlipBuyMarketLocationId` / `FlipSellMarketLocationId`) và reload.
- Thêm sort: `[ObservableProperty] ObservableCollection<string> sortModeOptions = ["Lợi nhuận", "ROI %"]`, `selectedSortMode`.
- Thêm `[RelayCommand] RefreshScannerCommand` → `LoadScannerAsync()`.
- Phương thức `Task LoadScannerAsync()`: gọi `_marketArbitrageService.Compute(buyId, sellId)`, gán vào `Opportunities` (sắp theo `SelectedSortMode`: Profit → `NetProfitSilver` giảm dần; ROI → `RoiPercent` giảm dần), chạy trên UI thread.
- **Tự động cập nhật:** subscribe `_tradeService.OnMarketOrdersChanged += () => Dispatcher.UIThread.Post(() => _ = LoadScannerAsync());` (trong constructor, giống cách `OnTradeAdded` đang được subscribe ở dòng ~75).
- **Inject:** thêm `MarketArbitrageService` vào constructor (DI có sẵn).
- Metric cards: `TotalOpportunities`, `BestNetProfitSilver`, `AvgRoiPercent` (tính từ Opportunities).

### b) `AlbionDataAvalonia/Views/FlipProfitView.axaml`
- **Không phá** 2 tab DataGrid hiện có.
- Thêm nút tab thứ 3 cạnh 2 nút tab (style `TabBtn`/`TabBtn.Active` có sẵn) — text tiếng Việt `Choose_BuySell_BestProfit` hoặc `Flip_ScannerTab` (xem Localization bên dưới).
- Phần `Grid.IsVisible="{Binding IsScannerTabSelected}"` chứa:
  - Một DataGrid giống hệt khối Closed-flips (item image cột đầu, Slate style, `CurrencyFormatConverter`) với cột: Item (image + name), Quality, Buy Location, Sell Location, Buy Price (converter), Sell Price (converter), Net Profit (green, signed), ROI % (gold), Amount.
  - Bộ lọc phía trên: ComboBox Buy Location, ComboBox Sell Location, ComboBox sort mode, nút 🔄 Refresh (`RefreshScannerCommand`).
  - Empty state riêng (giống khối `Flip_NoData`).

### c) Localization `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml` và `Strings.en-US.axaml`
- Thêm key (dùng `DynamicResource` trong XAML):
  - `Flip_ScannerTab`: "Quét chợ" / "Market Scanner"
  - `Flip_ScannerDesc`: "Cơ hội mua rẻ — bán đắt giữa 2 chợ" / "Buy low — sell high across markets"
  - `Flip_BuyLocation` / `Flip_SellLocation`, `Flip_SortBy`, `Flip_NetProfit`, `Flip_NoDataScanner`, `Flip_ChooseBuySell`, v.v. đủ cho cột + nhãn.
- Tham khảo cách các key `Flip_*` hiện có đang được định nghĩa trong 2 file này để giữ đúng format.

---

## 3. Phạm vi NGHIÊM CẤM chạm
- ❌ `TradeService.cs`, `MarketArbitrageService.cs`, `ArbitrageOpportunity.cs`, `UserSettings.cs`, `App.axaml.cs` → **thuộc Agy**.
- ❌ `docs/timeline.md`, `docs/handoff/**` → **thuộc Leader**.
- ❌ Không bật lại upload.

## 4. Báo cáo
- Thư mục `docs/tasks/2026-08-30_flip_market_scanner_ui/` với `01_plan.md`, `02_task.md`, `03_walkthrough.md`. KHÔNG ghi timeline.
- Commit tiếng Việt trên nhánh `feature/agent-omp`.
- Build kiểm tra: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` — **0 Error** (nếu file lock: `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"`).
