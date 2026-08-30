# 🤖 Lệnh cho AGENT AGY — Tầng Dữ liệu (Data Layer)

**Vai trò:** Agent data/backend.
**Worktree:** `C:\Users\User\Documents\CODE\albionpulse-wt-agy` — nhánh `feature/agent-agy`.
**Ngày:** 2026-08-30

---

## 1. Nhiệm vụ (Task)

Xây dựng **tầng dữ liệu** cho tính năng mới "Flip Maker — Bảng Chợ Cross-Market (arbitrage mua/bán)" trên tab Flip Maker.

### Bối cảnh người dùng
Người dùng muốn một bảng chợ giao dịch kiểu `albionfreemarket.com/flipper`:
- Load **Buy Order** (lệnh đang mua = `AuctionType.request`) và **Sell Order** (lệnh đang bán = `AuctionType.offer`) bắt được thụ động từ game.
- So sánh chênh lệch giữa **2 món đồ giống nhau ở 2 nơi** (cross-market). Ví dụ thực tế người dùng: **mua giá rẻ ở Black Market, bán giá cao ở Caerleon Market**.
- List ra các món có **lợi nhuận cao nhất**, sắp theo **cả lợi nhuận tuyệt đối lẫn ROI %**.

### Ràng buộc TUYỆT ĐỐI (bất khả xâm phạm — `docs/compliance.md`)
- ⛔ KHÔNG bật lại bất kỳ upload nào (`Post/Put`). Mọi thứ chỉ **ĐỌC** dữ liệu capture thụ động.
- ⛔ KHÔNG inject/auto-click/đọc bộ nhớ game.
- ✅ Chỉ dữ liệu từ sniffer thụ động (đã hợp lệ).

---

## 2. Việc cụ thể của AGY (chỉ các file này — file-scope boundary)

### a) Mở rộng bộ nhớ market order trong `AlbionDataAvalonia/Network/Services/TradeService.cs`
Hiện tại `marketOrdersCache` là `private Queue<MarketOrder>` cap **500**, chỉ lookup theo `Id` bằng `GetMarketOrderFromCache`. KHÔNG đủ cho scan arbitrage. Yêu cầu:
- Thêm `public event Action? OnMarketOrdersChanged;` — kích hoạt sau mỗi batch `AddMarketOrdersToCache(...)` ghi dữ liệu mới.
- Thêm `public IReadOnlyList<MarketOrder> GetMarketOrdersSnapshot()` — trả bản sao toàn bộ cache (không để lộ tham chiếu nội bộ).
- Nâng cap cache lên khoảng **5000** (hoặc dùng `ConcurrentDictionary<ulong, MarketOrder>` keyed theo `Id` để tránh trùng + snapshot nhanh). **Giữ nguyên chữ ký `AddMarketOrdersToCache(List<MarketOrder>)` và `GetMarketOrderFromCache(ulong)`** để không vỡ các handler hiện tại (`AuctionGetOffersResponseHandler`, `AuctionGetRequestsResponseHandler`).
- Không đổi DI registration; `TradeService` vẫn là singleton.

### b) Model kết quả `AlbionDataAvalonia/Network/Models/ArbitrageOpportunity.cs` (MỚI)
Thuộc tính (property — dạng đơn giản, `{ get; set; }`):
- `string ItemId` (unique name, như `ItemTypeId`), `string ItemName` (tên hiển thị),
- `byte QualityLevel`, `byte EnchantmentLevel`, `uint Amount`,
- `string BuyLocationId`, `string BuyLocationName`,
- `string SellLocationId`, `string SellLocationName`,
- `ulong BuyUnitSilver` (giá mua), `ulong SellUnitSilver` (giá bán),
- `long NetProfitSilver` (sau thuế/phí),
- `double RoiPercent`.

### c) Service mới `AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs` (MỚI)
- Constructor nhận `TradeService tradeService`, `AlbionDataAvalonia.Items.Services.ItemsIdsService itemsIdsService`.
- `public IReadOnlyList<ArbitrageOpportunity> Compute(int? buyMarketLocationId = null, int? sellMarketLocationId = null)`:
  - Lấy `tradeService.GetMarketOrdersSnapshot()`.
  - Group theo `(ItemTypeId, QualityLevel, EnchantmentLevel)`.
  - Trong mỗi nhóm:
    - **Sell price** = `offer` có `UnitPriceSilver` **THẤP NHẤT** tại location BÁN (sellMarketLocationId).
    - **Buy price** = `request` có `UnitPriceSilver` **CAO NHẤT** tại location MUA (buyMarketLocationId).
    - **Thuế/phí** áp trên giá bán: dùng hằng số, mặc định **6.5%** (đại diện thuế bán) — tham khảo `FlipAnalyzerService.cs:105` (`0.065` premium). `NetProfit = (BuyPrice − SellPrice) − SellPrice * 0.065`.
    - `RoiPercent = NetProfit / SellPrice * 100` (SellPrice > 0).
  - Chỉ giữ cơ hội `NetProfit > 0`. Kèm `Amount` (lấy `Amount` của lệnh request/buy).
  - Trả về sắp theo **NetProfitSilver giảm dần** (ViewModel sẽ sắp lại theo sort mode).
  - **Phân biệt market location:** dùng `AlbionLocations.ResolveMarketLocationId(order.LocationId)` (đã có, `AlbionDataAvalonia/Locations/AlbionLocations.cs:163`) để ánh xạ `LocationId` thô sang market id. So sánh với `buyMarketLocationId`/`sellMarketLocationId`.
  - Lấy tên hiển thị: `selectedMarketLocation = AlbionLocations.Get(int id)` hoặc qua `GetByIntId`; dùng `itemsIdsService.GetUsNameByUniqueName(itemTypeId)` cho tên item.
  - KHÔNG gọi mạng. KHÔNG đụng upload.

### d) Cấu hình location trong `AlbionDataAvalonia/Settings/UserSettings.cs`
- Thêm 2 thuộc tính lưu lựa chọn: `public int FlipBuyMarketLocationId { get; set; } = 3003;` (mặc định **Black Market**) và `public int FlipSellMarketLocationId { get; set; } = 3005;` (mặc định **Caerleon Market**).
- KHÔNG được chạm `UploadSpecsToAfm` (đang bị khóa cứng false — giữ nguyên).

### e) Đăng ký DI trong `AlbionDataAvalonia/App.axaml.cs`
- Thêm `collection.AddSingleton<MarketArbitrageService>();` (gần các singleton khác). `TradeService` đã được đăng ký sẵn.

---

## 3. Phạm vi NGHIÊM CẤM chạm
- ❌ `ViewModels/FlipProfitViewModel.cs`, `Views/FlipProfitView.axaml`, `Localization/Strings.*` → **thuộc Omp**.
- ❌ `docs/timeline.md`, `docs/handoff/**` → **thuộc Leader**.
- ❌ Không bật lại bất kỳ upload/Post/Put nào.

## 4. Báo cáo
- Sau khi xong: tạo thư mục `docs/tasks/2026-08-30_flip_market_scanner_data/` với `01_plan.md`, `02_task.md`, `03_walkthrough.md` (tự viết). KHÔNG ghi timeline.
- Commit tiếng Việt trên nhánh `feature/agent-agy`.
- Build kiểm tra: `C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln` — phải **0 Error** (nếu file lock: `powershell -Command "Stop-Process -Name AFMDataClient -Force -ErrorAction SilentlyContinue"`).
