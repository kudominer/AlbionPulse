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
  - `NetProfit = Sell × (1 − 6.5%) − Buy` (giá bán sau phí trừ giá mua); `ROI = NetProfit / Buy × 100%`.
  - **Hiện TẤT CẢ items đã quét** (không lọc theo lãi): item đủ 2 phía hiện lãi/ROI;
    item chỉ ở 1 chợ vẫn hiện tên + giá (phía kia = 0). Sắp xếp: lãi cao → cả 2 phía → 1 phía.
  - **Đơn vị giá:** `MarketOrder.UnitPriceSilver` lưu từ packet Photon theo đơn vị gốc
    (= silver × 10.000) giống `Trade.cs` (`/ 10000.0`). Scanner chia `/ 10_000` khi nạp giá
    mua/bán (so sánh min/max trên giá thô vì chia hằng số không đổi thứ tự) → cột
    Giá Mua / Giá Bán / Lãi / ROI hiển thị silver thật, không bị inflated ×10.000.
- **Location của order:** gói tin chợ **không gửi `LocationId`**; handler gán **theo vị trí nhân vật lúc lướt**
  (`playerState.Location.Id`) → orders quét ở Caerleon mang location 3005, quét ở Black Market mang 3003.
- **Cache:** `TradeService` lưu order keyed theo `Id`, cap **20000**, evict **FIFO thật** (queue thứ tự chèn)
  — đủ giữ cả offers + requests của một phiên lướt 2 chợ, không đá nhau.
- **Dữ liệu:** chỉ đọc từ `TradeService.GetMarketOrdersSnapshot()` (cache chợ capture thụ động) —
  hoàn toàn cục bộ, **không gọi mạng, không upload** (Compliance).
- **Khởi tạo dropdown (chống race):** `AlbionLocations` tải CDN **bất đồng bộ sau shell**; nếu
  `FlipProfitViewModel` đọc danh sách chợ lúc đó sẽ ra **rỗng** → dropdown trống → quét chợ 0 cơ hội
  dù dữ liệu đầy đủ. Fix: `AlbionLocations` phát **event `LocationsReady`** ngay khi tải xong;
  ViewModel subscribe và **repin `Mua tại`/`Bán tại`** trên UI thread; `GetSelectedMarketId` có
  fallback parse số (3005/3003). Không gọi mạng thêm — chỉ chờ dữ liệu sẵn sàng.
- **Chống treo khi lướt chợ nhanh (debounce):** `OnMarketOrdersChanged` bắn mỗi batch packet chợ
  (chạy trên thread mạng). Nếu mỗi lần bắn đều `Post` một `Compute()` lên UI thread thì lướt nhanh
  (burst) làm ngập UI thread → app lag rồi treo/crash. Fix: debounce cộng dồn mọi event trong cửa sổ
  **250 ms** thành **một** lần refresh duy nhất (dùng `CancellationTokenSource`); nếu refresh bị
  bỏ qua vì đang load danh sách flip, đánh dấu `_scannerRefreshPending` để chạy lại sau. Áp dụng cả
  cho thống kê Market ở Dashboard (`OnMarketOrdersChangedForStats`).

---

## 4. Hệ sinh thái Khởi động Thông minh & Tự động Kết nối (Smart Launcher & Auto-Connect)

### Mục đích
- Đảm bảo người dùng không bao giờ bị quên bật app khi chơi game, hỗ trợ mở game 1-chạm đồng bộ và tự động điều tiết tài nguyên máy tính.

### Các thành phần chính
1. **Game Process Watcher (Bộ giám sát tiến trình):**
   - Định kỳ kiểm tra sự xuất hiện của tiến trình `Albion-Online`, `Albion-Online_BE`, hoặc `AlbionLauncher`.
   - Khi phát hiện game bật: Tự động đánh thức Packet Sniffer, làm mới trạng thái Dashboard và gửi thông báo kết nối.
   - Khi game tắt: Tự động đưa Sniffer vào chế độ Idle (ngủ tiết kiệm CPU/RAM).
2. **One-Click Game Launcher (Khởi chạy 1-chạm):**
   - Tự động dò tìm file thực thi game qua Registry Windows (Steam/Standalone) hoặc các đường dẫn chuẩn (`C:\Program Files\AlbionOnline\game\Albion-Online.exe`, `...\steamapps\common\Albion Online\...`).
   - Cung cấp nút bấm Gaming trên Dashboard để mở game ngay lập tức.
3. **Desktop Shortcut Generator (Tạo Shortcut Thông minh):**
   - Tự động tạo file shortcut hoặc script tiện ích ngoài màn hình Desktop (`AlbionPulse & Game.lnk`) giúp mở cả công cụ và game trong 1 cú click chuột.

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
- Dữ liệu cập nhật realtime qua `TradeService.OnMarketOrdersChanged` — đếm snapshot nội bộ, không phụ
  thuộc đăng nhập, không upload, 100% tuân thủ Compliance.
