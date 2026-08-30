# Kế hoạch triển khai V2: Việt hóa UI, Modern Dark Theme & Phân tích Lợi nhuận Flip (Local Flip Analyzer)

Bản kế hoạch V2 cập nhật dựa trên phản hồi của bạn:
1. **Việt hóa có chọn lọc:** Giữ nguyên các thuật ngữ game quen thuộc (Silver, Fame, DPS, Market, Tier, Enchantment, ROI, v.v.).
2. **Nâng cấp Dark Theme Slate/Zinc:** Hiện đại, sang trọng, độ tương phản cao, êm mắt khi chơi game đêm.
3. **Tính năng mới: Phân tích Lợi nhuận Flip tại Local (Flip Profit Analyzer):**
   - Ghép cặp tự động theo chuẩn **FIFO** (Mua trước bán trước).
   - Hỗ trợ **Flip Cross-city** (tùy chọn bật/tắt: ghép trong cùng thành phố hoặc mua ở thành phố A bán ở thành phố B).
   - Hiển thị cả **Closed Flips** (Giao dịch đã chốt lời/lỗ) và **Open Flips / Inventory** (Hàng đã mua đang tồn kho chưa bán, giá vốn trung bình).

---

## 1. Cơ chế tính toán Flip Profit (Local)

### A. Công thức tính Lợi nhuận (Net Profit) & ROI:
- **Chi phí mua (Total Buy Cost):** `UnitSilver (Buy) × Amount` (không thuế).
- **Doanh thu bán (Gross Sell):** `UnitSilver (Sell) × Amount`.
- **Thuế & Phí (Taxes & Fees):**
  - Có Premium: 2.5% Setup Fee + 4.0% Sales Tax = **6.5%**.
  - Không Premium: 5.0% Setup Fee + 8.0% Sales Tax = **13.0%**.
  - Áp dụng trực tiếp theo trạng thái `HasPremium` của từng giao dịch (hoặc cài đặt mặc định).
- **Lợi nhuận ròng (Net Profit):** `Gross Sell - Thuế Bán - Total Buy Cost`.
- **Tỷ suất sinh lời (ROI):** `(Net Profit / Total Buy Cost) × 100%`.

### B. Thuật toán ghép cặp (Matching Engine - FIFO):
1. Lấy toàn bộ danh sách `Trades` (Operation = Buy / Sell, không bị Deleted) sắp xếp theo thời gian tăng dần `DateTime ASC`.
2. Hàng đợi mua (Buy Queue) lưu từng lô hàng theo `(ItemId, QualityLevel, LocationId [nếu không bật cross-city])`.
3. Khi gặp giao dịch `Sell`:
   - Khớp trừ dần số lượng từ các lô `Buy` cũ nhất trong hàng đợi (FIFO).
   - Tạo ra bản ghi **Closed Flip**: gồm Thời gian mua, Thời gian bán, Nơi mua, Nơi bán, Giá mua, Giá bán, Lợi nhuận ròng, ROI.
4. Lượng hàng còn lại trong hàng đợi `Buy Queue` chưa được khớp bán sẽ trở thành **Open Flips / Hàng tồn kho**:
   - Hiển thị: Tên vật phẩm, Số lượng tồn, Giá vốn trung bình, Nơi đang giữ hàng.

---

## 2. Thiết kế Giao diện Flip Profit (UI/UX)

Thêm một tab mới trên thanh điều hướng bên trái: **"Flip Market" / "Lợi nhuận Flip"**.

Giao diện gồm 3 khu vực:
1. **Thẻ thống kê tổng quan (Summary Cards):**
   - **Tổng lợi nhuận ròng (Total Net Profit):** Màu xanh lá (nếu lãi) hoặc đỏ (nếu lỗ), định dạng Silver đẹp mắt.
   - **Tỷ suất sinh lời trung bình (Avg ROI):** `%`.
   - **Tổng vốn đang đọng (Capital in Open Flips):** Giá trị hàng tồn kho chưa bán.
   - **Tỷ lệ giao dịch có lãi (Win Rate):** Số flip thắng / Tổng số flip.
2. **Bộ lọc & Điều khiển (Controls Bar):**
   - Toggle: `[x] Cho phép ghép khác thành phố (Cross-City Flips)`.
   - Lọc theo: Trạng thái (`Đã bán (Closed)` / `Đang tồn (Open)` / `Tất cả`), Thành phố, Tên Item.
   - Khoảng thời gian: Hôm nay / 7 ngày / 30 ngày / Tất cả.
3. **Bảng dữ liệu chi tiết (DataGrid):**
   - **Cột:** Icon + Tên Item, Tier/Quality, Mua tại, Bán tại, Số lượng, Giá mua TB, Giá bán TB, Thuế, Lợi nhuận Silver, ROI (%), Thời gian giữ hàng.

---

## 3. Danh sách tệp thay đổi & Tạo mới (Proposed Changes)

### Module Flip Profit (Mới)
- **[NEW]** `AlbionDataAvalonia/Network/Models/FlipRecord.cs`: Model đại diện cho Closed Flip và Open Flip.
- **[NEW]** `AlbionDataAvalonia/Network/Services/FlipAnalyzerService.cs`: Service xử lý thuật toán FIFO ghép lệnh, tính thuế, phân loại Closed/Open.
- **[NEW]** `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`: ViewModel quản lý dữ liệu, bộ lọc, tổng kết của tab Flip Profit.
- **[NEW]** `AlbionDataAvalonia/Views/FlipProfitView.axaml` & `.cs`: Giao diện hiển thị tab Flip Profit.

### Module Localization & UI Theme (Cập nhật có chọn lọc thuật ngữ game)
- **[NEW]** `AlbionDataAvalonia/Localization/Strings.vi-VN.axaml`: Tài nguyên tiếng Việt giữ lại thuật ngữ quen thuộc (Silver, Fame, DPS, Market, Flip, Tier...).
- **[NEW]** `AlbionDataAvalonia/Localization/Strings.en-US.axaml`: Tài nguyên tiếng Anh chuẩn.
- **[NEW]** `AlbionDataAvalonia/Localization/LocalizationService.cs`: Quản lý nạp dictionary và chuyển đổi runtime.
- **[NEW]** `AlbionDataAvalonia/Converters/CurrencyFormatConverter.cs`: Bộ format hiển thị số Silver đẹp mắt (phân cách hàng nghìn `1,250,000` hoặc rút gọn `1.25M`).
- **[MODIFY]** `AlbionDataAvalonia/App.axaml`: Thay thế theme nâu cũ bằng **Dark Slate/Zinc Palette** cao cấp.
- **[MODIFY]** `AlbionDataAvalonia/Views/MainView.axaml` & `MainWindow.axaml`: Thêm nút tab Flip Profit vào menu điều hướng và cập nhật các liên kết DynamicResource.
- **[MODIFY]** `AlbionDataAvalonia/Views/SettingsView.axaml`: Thêm lựa chọn Ngôn ngữ (Tiếng Việt / English).

### Tài liệu hóa tính năng (Tuân thủ quy tắc dự án)
- **[NEW]** `docs/features.md`: Ghi lại chi tiết cơ chế hoạt động của hệ thống Localization, Dark Theme và Flip Analyzer.

---

## 4. Kế hoạch kiểm chứng (Verification Plan)

### Kiểm tra biên dịch:
```powershell
C:\Users\User\.dotnet\dotnet.exe build -c Debug AlbionDataAvalonia.sln
```
Yêu cầu: `0 Error(s)`.

### Kiểm tra chạy thực tế:
1. Mở ứng dụng, kiểm tra menu xuất hiện tab mới: **Flip Market**.
2. Kiểm tra tab **Flip Market**:
   - Khi có dữ liệu trade Buy/Sell, thuật toán FIFO có tự động tính ra các cặp flip chính xác.
   - Thử bật/tắt toggle **Cross-city** xem các cặp flip từ 2 thành phố khác nhau có tự động cập nhật lại không.
   - Chuyển sang tab **Đang mở (Open)** để xem lượng hàng tồn kho chưa bán.
3. Kiểm tra tính năng đổi ngôn ngữ trong Cài đặt và độ sắc nét của bảng màu Dark Slate/Zinc mới.
