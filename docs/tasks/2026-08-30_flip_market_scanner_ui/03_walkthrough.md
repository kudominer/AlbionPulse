# 🔍 Walkthrough — Tab "Quét chợ" (Market Scanner) trong Flip Maker

**Agent:** OMP (UI/UX) · **Ngày:** 2026-08-30

---

## 1. Luồng dữ liệu (UI layer chỉ Display — compliance an toàn)

```
MarketArbitrageService.Compute(buyMarketLocationId, sellMarketLocationId)
        │  (Agy: đọc tradeService.GetMarketOrdersSnapshot(), group, NetProfit/Roi)
        ▼
List<ArbitrageOpportunity>  (ItemId, ItemName, QualityLevel, EnchantmentLevel, Amount,
                              Buy/SellLocationId+Name, Buy/SellUnitSilver, NetProfitSilver, RoiPercent)
        │   OMP sắp theo SelectedSortMode (Profit → NetProfitSilver desc; ROI → RoiPercent desc)
        ▼
ObservableCollection<ArbitrageOpportunity> Opportunities  →  DataGrid (bind 1 chiều, ĐỌC)
```

Không có **bất kỳ** `Post/Put/Upload` nào trong toàn bộ luồng — chỉ đọc dữ liệu capture thụ động. ✅

---

## 2. Các mốc thực hiện

### Bước 1 — ViewModel (`FlipProfitViewModel.cs`)
- **Thêm DI:** field `_marketArbitrageService` + tham số constructor
  (`MarketArbitrageService marketArbitrageService`). `FlipProfitViewModel` được tạo qua
  `AddSingleton<FlipProfitViewModel>()` nên tham số mới tự resolve sau khi Agy đăng ký
  `AddSingleton<MarketArbitrageService>()`.
- **3-tab state:** thêm `IsScannerTabSelected`; `SelectClosedTab/SelectOpenTab` giờ cũng tắt
  `IsScannerTabSelected`; `SelectScannerTab` tắt Closed + bật Scanner. Thêm computed
  `IsOpenTabSelected = !IsClosedTabSelected && !IsScannerTabSelected` để 3 nút tab loại trừ nhau.
- **Bộ lọc location:** trong constructor `InitializeScanner()` lấy `AlbionLocations.GetMarketLocations()`
  → `BuyLocationOptions`/`SellLocationOptions` (tên thân thiện). `SelectedBuyLocation`/`SelectedSellLocation`
  khởi tạo từ `UserSettings.FlipBuyMarketLocationId` (3003) / `FlipSellMarketLocationId` (3005),
  dùng helper `ResolveFriendlyName`/`GetSelectedMarketId` để map tên ↔ `IdInt`.
- **Sort:** `SortModeOptions = ["Lợi nhuận", "ROI %"]`.
- **Load & tái sort:** `LoadScannerAsync()` gọi `Compute(buyId.Value, sellId.Value)`, sắp theo
  `SelectedSortMode`, gán `Opportunities`. Chạy trên UI thread (gọi từ `RefreshScannerCommand` và
  `Dispatcher.UIThread.Post` trong `OnMarketOrdersChanged`).
- **Auto refresh:** subscribe `_tradeService.OnMarketOrdersChanged += OnMarketOrdersChanged;`
  (chính xác giống pattern `OnTradeAdded` hiện có).
- **Summary metric:** `TotalOpportunities`, `BestNetProfitSilver` (Max NetProfit), `AvgRoiPercent`
  (Average) — raise qua `OnOpportunitiesChanged`.

### Bước 2 — View (`FlipProfitView.axaml`)
- **Tab bar:** thêm nút thứ 3 `Classes.Active="{Binding IsScannerTabSelected}"`
  `Command="{Binding SelectScannerTabCommand}"`, text `Flip_ScannerTab`.
  Đổi nút Open sang `IsOpenTabSelected` để tránh Active nhầm.
- **Open grid:** đổi `IsVisible="{Binding !IsClosedTabSelected}"` → `IsVisible="{Binding IsOpenTabSelected}"`
  (không hiện khi đang ở tab Scanner).
- **Scanner grid** (`Grid IsVisible="{Binding IsScannerTabSelected}"`, RowDefinitions Auto,Auto,*):
  1. **Metric cards** — 3 thẻ: Tổng cơ hội / Lợi nhuận tốt nhất (`CurrencyConverter` Signed, green) / ROI TB (gold).
  2. **Filter row** (Border + WrapPanel): ComboBox Mua, ComboBox Bán, ComboBox sắp xếp,
     nút 🔄 `RefreshScannerCommand` (text `Flip_ScannerRefresh`).
  3. **DataGrid** cột:
     - Item: `Image` + `items:LazyItemImage.ItemUniqueName="{Binding ItemId}"`
       + `items:LazyItemImage.Quality="{Binding QualityLevel}"` (Agy không có `ImageQuality`; dùng QualityLevel) + `ItemName` + `ItemId`.
     - `Common_Quality` → `QualityLevel`.
     - `Flip_BuyLocation` → `BuyLocationName`, `Flip_SellLocation` → `SellLocationName`.
     - `Flip_BuyPrice`/`Flip_SellPrice` → `BuyUnitSilver`/`SellUnitSilver` (`CurrencyConverter`).
     - `Flip_NetProfitColumn` → `NetProfitSilver` (Signed, `AFMProfitGreen`).
     - `Flip_ROIColumn` → `RoiPercent` (`{0:F1}%`, `AFMAccentGold`).
     - `Flip_Amount` → `Amount` (`{0:N0}`).
  4. **Empty state** `Flip_NoDataScanner` (🔍).
- Khối Closed/Open giữ nguyên, chỉ đổi binding nút/grid Open như trên.

### Bước 3 — Localization
Thêm key `Flip_*` song ngữ (vi-VN / en-US) với đúng format `x:String x:Key=...` trong
`ResourceDictionary` của 2 file `Strings.*.axaml`.

---

## 3. Build & kết quả

Lệnh build: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln`

> **Lưu ý:** tại thời điểm OMP làm, **chưa merge** file data của Agy nên build có thể báo lỗi
> **thiếu stub** — đây là dự kiến theo `AGENT_OMP.md`. Lỗi liệt kê trong mục 4 dưới đây.

## 4. Lỗi thiếu stub (dự kiến — thuộc Agy, sẽ hết sau khi merge)
| Lỗi | Nguyên nhân | File Agy sẽ bổ sung |
|---|---|---|
| `ArbitrageOpportunity` không tìm thấy | Model chưa có | `Network/Models/ArbitrageOpportunity.cs` |
| `MarketArbitrageService` không tìm thấy | Service chưa có | `Network/Services/MarketArbitrageService.cs` (+ DI) |
| `TradeService` không có `OnMarketOrdersChanged` | Event chưa thêm | sửa `Network/Services/TradeService.cs` |
| `UserSettings` thiếu `FlipBuy/SellMarketLocationId` | Property chưa thêm | sửa `Settings/UserSettings.cs` |

## 5. Ghi chú khớp spec
- Các binding XAML đúng tên thuộc tính trong spec Agy (`AGENT_AGY.md` §2b):
  `ItemId`, `ItemName`, `QualityLevel`, `BuyLocationName`, `SellLocationName`, `BuyUnitSilver`,
  `SellUnitSilver`, `NetProfitSilver`, `RoiPercent`, `Amount` — sẽ khớp sau khi merge.
- `Compute` của Agy nhận `int?` — OMP truyền `buyId.Value`/`sellId.Value` (int → int? implicit).
