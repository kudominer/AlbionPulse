# Tài liệu Tính năng (Features Documentation) - AlbionPulse

Tài liệu này ghi lại cơ chế hoạt động và cấu trúc kỹ thuật của các tính năng mới được phát triển trong dự án **AlbionPulse**.

---

## 1. Hệ thống Đa ngôn ngữ (Localization)

### Mục đích & Phạm vi
- Hỗ trợ chuyển đổi linh hoạt giữa **Tiếng Việt** (ngôn ngữ mặc định) và **Tiếng Anh**.
- Tuân thủ nguyên tắc chọn lọc thuật ngữ game: Giữ nguyên các từ ngữ thông dụng mà cộng đồng game thủ Albion Online tại Việt Nam sử dụng phổ biến (ví dụ: *Silver, Fame, DPS, Market, Flip, Tier, Enchantment, ROI, Caerleon, v.v.*) để đảm bảo độ tự nhiên và dễ hiểu nhất.

### Cơ chế hoạt động
- **Kiến trúc:** Dựa trên `DynamicResource` của Avalonia kết hợp với `LocalizationService`.
- **Nguồn tài nguyên:**
  - `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml`: ResourceDictionary chứa bản dịch tiếng Việt.
  - `AlbionDataAvalonia/Localization/Strings.en-US.axaml`: ResourceDictionary chứa chuỗi gốc tiếng Anh.
- **Cơ chế chuyển đổi runtime:**
  - `LocalizationService.SetLanguage(string cultureCode)` nạp tệp XAML tương ứng qua `AvaloniaXamlLoader`.
  - Thay thế hoặc merge trực tiếp vào `Application.Current.Resources.MergedDictionaries`.
  - Toàn bộ giao diện XAML sử dụng `{DynamicResource String_KeyName}` sẽ tự động cập nhật ngay lập tức mà không cần khởi động lại ứng dụng.
  - Tùy chọn ngôn ngữ được lưu cố định vào `user_settings.json`.

---

## 2. Bảng màu Hiện đại (Modern Slate/Zinc Dark Theme)

### Mục đích
- Khắc phục tình trạng giao diện màu nâu đất sẫm (`#5D4037`, `#3B0F0B`) tương phản kém, gây khó đọc chữ và số liệu nhỏ khi chơi game trong phòng tối.

### Cấu hình màu sắc
- **Nền chính (Window/App Background):** `#121214` (Deep Zinc/Slate).
- **Thẻ nội dung & Khung viền (Cards/Surfaces):** `#1E1E24` với viền `#2E2E38`.
- **Màu điểm nhấn (Accents):**
  - Vàng Gold/Orange (`#F59E0B`): Đại diện cho Silver, Giá trị thị trường và Trạng thái chính.
  - Xanh Emerald (`#10B981`): Đại diện cho Lợi nhuận ròng dương, Hồi máu, Trạng thái thành công.
  - Đỏ Ruby (`#EF4444`): Đại diện cho Lỗ vốn, Sát thương, Cảnh báo.
  - Xám Bạc (`#A1A1AA` & `#E4E4E7`): Chữ phụ và chữ chính độ tương phản cao đạt chuẩn WCAG.

---

## 3. Bộ phân tích Lợi nhuận Flip tại Local (Flip Profit Analyzer)

### Mục đích
- Cung cấp công cụ tính toán và theo dõi biên độ lợi nhuận từ việc buôn bán/lật đồ trên thị trường (Market Flips) hoàn toàn cục bộ (Local / Offline), không cần phụ thuộc vào dịch vụ trả phí bên ngoài.

### Thuật toán ghép cặp (Matching Engine - FIFO)
1. **Dữ liệu đầu vào:** Bảng `Trades` trong SQLite cục bộ (`Operation = Buy` hoặc `Operation = Sell`, `Deleted = false`).
2. **Quy trình khớp lệnh FIFO (First-In, First-Out):**
   - Đọc các giao dịch theo thứ tự thời gian tăng dần (`DateTime ASC`).
   - Phân loại đơn `Buy` vào hàng đợi (Buy Queue) theo chìa khóa:
     - Chế độ thường: `(ItemId, QualityLevel, LocationId)`
     - Chế độ Cross-city: `(ItemId, QualityLevel)` (bỏ qua điều kiện LocationId để ghép mua ở TP này bán ở TP khác).
   - Khi gặp một đơn `Sell`:
     - Tìm lô hàng `Buy` có sẵn trong hàng đợi theo thứ tự từ cũ nhất đến mới nhất.
     - Khớp trừ số lượng:
       - Nếu số lượng Sell nhỏ hơn số lượng Buy: Trừ bớt số lượng lô Buy, sinh ra một bản ghi **Closed Flip** tương ứng.
       - Nếu số lượng Sell lớn hơn: Khớp hết lô Buy đó và tiếp tục lấy tiếp lô Buy kế tiếp cho đến khi đủ số lượng Sell (hoặc hết hàng trong hàng đợi).
3. **Phân loại trạng thái:**
   - **Closed Flips (Đã hoàn tất):** Các cặp Buy ↔ Sell đã được khớp trọn vẹn hoặc khớp từng phần.
   - **Open Flips / Inventory (Đang mở / Tồn kho):** Các lô hàng Mua chưa có đơn Bán tương ứng. Hiển thị số lượng tồn và giá vốn trung bình.

### Công thức tính tài chính & Thuế
- **Tổng chi phí mua:** `UnitSilver (Buy) × Amount`.
- **Tổng doanh thu bán:** `UnitSilver (Sell) × Amount`.
- **Thuế & Phí giao dịch:**
  - Có Premium: 2.5% Setup Fee + 4.0% Sales Tax = **6.5%**.
  - Không có Premium: 5.0% Setup Fee + 8.0% Sales Tax = **13.0%**.
- **Lợi nhuận ròng (Net Profit):** `Doanh thu bán - Thuế bán - Chi phí mua`.
- **Tỷ suất lợi nhuận (ROI):** `(Net Profit / Chi phí mua) × 100%`.

### Tab "Quét chợ" (Flip Maker — bảng chợ Cross-Market)
- **Mục đích:** Liệt kê cơ hội arbitrage **mua rẻ ở 1 chợ → bán đắt ở 1 chợ khác** (giống
  `albionfreemarket.com/flipper`). Mặc định: mua tại **Caerleon Market** (3005), bán tại **Black Market** (3003)
  — đúng chiều dữ liệu bắt thụ động khi user lướt chợ TP (offers) rồi sang Black Market (requests).
- **Chiều tính đúng:**
  - Ở chợ **MUA**: lấy lệnh **bán (offer) giá thấp nhất** — đây là giá thực tế bạn phải trả để mua.
  - Ở chợ **BÁN**: lấy lệnh **mua (request) giá cao nhất** — đây là giá thực tế bạn nhận khi bán.
  - **Thuế tùy chọn Premium / Non-Premium:** mặc định Premium **6.5%** (`4% thuế + 2.5% setup`) hoặc Non-Premium **10.5%** (`8% thuế + 2.5% setup`), bật/tắt ngay trên thanh lọc tab Quét chợ (`UserSettings.FlipScannerUsePremiumTax`). Công thức: `NetProfit = Sell × (1 − feeRate) − Buy`; `ROI = NetProfit / Buy × 100%`.
  - **Lọc linh hoạt & hiển thị trực quan:** hỗ trợ ô tìm kiếm `SearchText` (debounce 150ms), checkbox *"Chỉ hiện có lãi"* (`OnlyProfitableScanner`), cột **Độ mới** (`<1p`, `5p`, `1g...`), và màu xanh/đỏ/xám cho lãi/lỗ/thiếu phía qua `ProfitBrushConverter`.
  - **Ưu tiên sắp xếp & chỉ số chính xác:** luôn ưu tiên nhóm đủ 2 phía (`HasBothSides`) đứng trước nhóm thiếu 1 phía; `BestNetProfitSilver` và `AvgRoiPercent` chỉ tính trên nhóm đủ 2 phía (không bị kéo lệch bởi item 1 phía có ROI = 0).
  - **Đơn vị giá:** `MarketOrder.UnitPriceSilver` lưu từ packet Photon theo đơn vị gốc
    (= silver × 10.000) giống `Trade.cs` (`/ 10000.0`). Scanner chia `/ 10_000` khi nạp giá
    mua/bán (so sánh min/max trên giá thô vì chia hằng số không đổi thứ tự) → cột
    Giá Mua / Giá Bán / Lãi / ROI hiển thị silver thật, không bị inflated ×10.000.
- **Location, Server & Thời gian của order (chống race):** gói tin chợ **không gửi `LocationId`**; handler gán `LocationId`, `CapturedAtUtc` và `ServerId` **trước** khi gọi `AddMarketOrdersToCache(...)` để mọi subscriber luôn nhận đủ dữ liệu hợp lệ.
- **Cache đồng bộ & Lưu bền vững qua phiên (JSON Local Snapshot):** `TradeService` dùng `_marketCacheLock` đồng bộ hóa `Dictionary` + `Queue` FIFO (cap **20.000**) + bộ đếm O(1) `GetMarketOrderStats()`; lọc TTL mặc định **60 phút** và theo `ServerId`. Snapshot tự lưu nền (debounce 15 giây + flush khi thoát) ra `%LocalAppData%\AFMDataClient\data\market-orders-cache.json` bằng ghi nguyên tử (`.tmp` → `File.Move`), nạp lại tự động khi mở app (không cần EF migration, 100% cục bộ).
- **Dữ liệu:** chỉ đọc từ `TradeService.GetMarketOrdersSnapshot()` (cache chợ capture thụ động) —
  hoàn toàn cục bộ, **không gọi mạng, không upload** (Compliance).
- **Khởi tạo dropdown (chống race):** `AlbionLocations` tải CDN **bất đồng bộ sau shell**; nếu
  `FlipProfitViewModel` đọc danh sách chợ lúc đó sẽ ra **rỗng** → dropdown trống → quét chợ 0 cơ hội
  dù dữ liệu đầy đủ. Fix: `AlbionLocations` phát **event `LocationsReady`** ngay khi tải xong;
  ViewModel subscribe và **repin `Mua tại`/`Bán tại`** trên UI thread; `GetSelectedMarketId` có
  fallback parse số (3005/3003). Không gọi mạng thêm — chỉ chờ dữ liệu sẵn sàng.
- **Chống treo khi lướt chợ nhanh (debounce nền + `Task.Run`):** `OnMarketOrdersChanged` bắn mỗi batch packet chợ trên thread mạng. `FlipProfitViewModel` và `MainViewModel` dùng `Interlocked.Exchange` + `Dispose()` cho `CancellationTokenSource`, delay **250 ms** ngay trên ThreadPool (không spam `Dispatcher.UIThread.Post`), chạy `MarketArbitrageService.Compute(...)` trong `Task.Run(...)`, và chỉ tính scanner khi tab Quét chợ đang mở (`_isScannerTabActive`). Dashboard đọc bộ đếm O(1) thay vì duyệt lại 20.000 phần tử.

---

## 4. Hệ sinh thái Launcher Chuẩn BattlEye & Chế độ Thụ động Tuyệt đối (BattlEye-Safe Launcher)

### Mục đích
- Đảm bảo tách biệt 100% giữa ứng dụng AlbionPulse với tiến trình game / BattlEye Anti-Cheat (zero process query), đồng thời vẫn giữ tiện ích mở game 1-chạm an toàn qua launcher chính thức của Sandbox Interactive.

### Các thành phần chính
1. **Zero Process Watcher (Chế độ Nghe Mạng Thụ động Thuần túy):**
   - Đã gỡ bỏ hoàn toàn bộ quét tiến trình game (`CreateToolhelp32Snapshot` / `Process.GetProcessesByName` / timer 3 giây). Ứng dụng không liệt kê, không chạm và không mở bất kỳ handle nào vào tiến trình `Albion-Online` / `Albion-Online_BE` / `AlbionLauncher`.
   - Trạng thái kết nối trên Dashboard (`GameRunningStatusText`, `GameStatusBrush`) dựa hoàn toàn vào gói tin UDP port 5056 nhận được thụ động qua `PlayerState.IsInGame`.
   - **Single-Instance & Gọi lại cửa sổ:** Named Mutex (`AlbionPulse`) được kiểm tra ngay tại `Program.Main()` trước khi khởi tạo Avalonia. Khi mở đúp shortcut `AlbionPulse & Game` lúc app đã chạy, tiến trình phụ gửi tín hiệu qua `EventWaitHandle` (`AlbionPulse_ShowWindowSignal`) để gọi cửa sổ chính lên tiền cảnh rồi thoát sạch (`ExitCode = 0`).
2. **Official Launcher Only (`AlbionLauncher.exe`):**
   - `GameLauncherService.DetectGameExecutablePath()` chỉ tìm file **`launcher\AlbionLauncher.exe`** chính thức (Standalone / Steam), tuyệt đối không mở trực tiếp `game\Albion-Online.exe` bỏ qua BattlEye Launcher.
   - `NormalizeConfiguredLauncherPath()` tự động chuyển đường dẫn cũ trong `UserSettings.json` (nếu trỏ nhầm vào `game\Albion-Online.exe`) sang `launcher\AlbionLauncher.exe` ngay khi mở app; màn hình Cài đặt hiển thị cảnh báo BattlEye nếu người dùng nhập đường dẫn trỏ thẳng file game.
3. **Desktop Shortcut Generator (Tạo Shortcut):**
   - Tạo file shortcut ngoài màn hình Desktop (`AlbionPulse & Game.lnk`) gắn trực tiếp icon AlbionPulse mới.

---

## 5. Thống kê Market Offline trên "Tổng quan" (Dashboard)

### Bối cảnh
Sau khi tắt hoàn toàn upload (Compliance Vòng 2), các ô thống kê upload cũ trên Dashboard
("Thành công/Thất bại/Hàng đợi/Tác vụ chạy") không còn ý nghĩa: upload no-op luôn trả `Failed`,
nên ô "Fail" tăng vô hạn mỗi lần game lướt chợ, gây hiểu nhầm "app hỏng".

### Giải pháp (chỉ đọc cache cục bộ — không gọi mạng)
- Bỏ 2 khu "Dữ liệu Công khai (AODP)" / "Dữ liệu Riêng tư (AFM)" và 2 ô "Hàng đợi/Tác vụ chạy".
- Thay bằng thẻ **"Thống kê Market"**:
  - **Lệnh bán (Offers)**: số `AuctionType.offer` trong cache chợ.
  - **Lệnh mua (Requests)**: số `AuctionType.request` trong cache chợ.
  - **Tổng lệnh đang cache**: tổng số `MarketOrder` trong `TradeService.GetMarketOrdersSnapshot()`.
  - **EMV (Giá ước tính)**: giữ từ cache `ItemEstimatedMarketValueService` (đã cập nhật realtime).
- Đèn trạng thái + đèn xanh/đỏ tự cập nhật theo `IsCapturingMarketData` (có lệnh trong cache hay không);
  dòng chờ game khi chưa có dữ liệu.
- Dữ liệu cập nhật realtime qua `TradeService.OnMarketOrdersChanged` — đọc trực tiếp bộ đếm O(1) `TradeService.GetMarketOrderStats()`, không phụ thuộc đăng nhập, không upload, 100% tuân thủ Compliance.

---

## 6. Bộ Nhận diện Icon AlbionPulse & Khóa Auto-Updater Upstream
- **Bộ Icon thống nhất:** Thay thế toàn bộ 6 file icon cũ (`afm-logo.*`, `albiondata-client.*`, `logo.ico`, `logo.icns`) bằng bộ icon **AlbionPulse** mới (`albionpulse.png`, multi-size `albionpulse.ico` 16–256px, `albionpulse.icns`), sinh tự động từ `scripts/generate_app_icons.ps1`. Gắn `<ApplicationIcon>` vào `AlbionDataAvalonia.Desktop.csproj` để nhúng thẳng vào `AFMDataClient.exe` và Desktop shortcut.
- **Khóa Auto-Updater Upstream:** Xóa `LatestVersionUrl` / `LatesVersionDownloadUrl` trỏ về `JPCodeCraft/AlbionDataAvalonia` trong `DefaultAppSettings.json`, vô hiệu hóa tải `DefaultAppSettings.json` từ CDN upstream trong `SettingsManager.cs`, và chỉ chạy `_updateTimer` trong `App.axaml.cs` khi có URL fork riêng — ngăn triệt để tình trạng bản upstream tự tải đè làm bật lại upload và crash do lệch migration SQLite.
