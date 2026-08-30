# 04_plan_round3.md — Fix tận gốc "Quét chợ vẫn trống" (Round 3 — timing race)

**Ngày:** 2026-08-30 (23:00–23:20)
**Loại:** Fix sau khi user test lần 3 — Leader tự làm (logic rõ)
**Trạng thái:** ✅ Hoàn thành — build 0 Error

---

## 1. Triệu chứng (lần test thứ 3)
- User lướt **Caerleon Market** (nhiều offers) rồi sang **Black Market** (nhiều requests),
  cache lên tới **3.257+ lệnh**.
- Tab **"Quét chợ" vẫn trống trơn**: 0 cơ hội, và — quan trọng — 2 dropdown
  **"Mua tại" / "Bán tại" trống/đen** (không hiện tên chợ nào), trong khi dropdown
  "Sắp xếp" vẫn hiện "Lợi nhuận".
- Dòng diagnostic `Market arbitrage: computed ...` **KHÔNG BAO GIỜ xuất hiện** trong log
  dù dữ liệu đầy đủ → tức là `Compute()` **không bao giờ được gọi** với ID chợ hợp lệ.

## 2. Nguyên nhân gốc — RACE KHI KHỞI ĐỘNG (timing)
- `FlipProfitViewModel` được DI dựng **lúc shell** (window) tạo ra.
- `AlbionLocations` chỉ điền danh sách địa điểm **sau đó ~1–1.5 giây** qua
  `Task.WhenAll(Task.Run(AlbionLocations.InitializeAsync))` (App.axaml.cs:263-268).
- Log khởi động minh chứng:
  ```
  12:01:14.972 [INF] Startup shell created in 1586 ms     ← VM dựng, đọc danh sách ĐỊA ĐIỂM (rỗng)
  12:01:15.054 [INF] Initializing locations service...      ← mới bắt đầu tải
  12:01:16.095 [INF] Locations service initialized.        ← danh sách đầy sau 1.1s
  ```
- Vì vậy `InitializeScanner()` chạy khi `AlbionLocations` **rỗng** → dropdowns trống,
  `SelectedBuyLocation`/`SelectedSellLocation` = `string.Empty`.
- Mọi lần `LoadScannerAsync()` sau đó: `GetSelectedMarketId("")` = **null** →
  **return sớm, `Opportunities = []`** — dù dữ liệu scan có đầy, `Compute()` không bao giờ chạy.

## 3. Giải pháp (thuần adapt, không gọi mạng)
### AlbionLocations.cs
- Thêm **static event `LocationsReady`** — phát 1 lần ngay sau khi `InitializeAsync()` kết thúc
  (kể cả khi thất bại, để subscriber tự kiểm tra).

### FlipProfitViewModel.cs
- Constructor: subscribe `AlbionLocations.LocationsReady += OnLocationsReady` + vẫn gọi
  `InitializeScanner()` ngay (phòng trường hợp đã sẵn sàng).
- `OnLocationsReady`: `Dispatcher.UIThread.Post(InitializeScanner)` — **repin dropdowns** khi
  danh sách địa điểm đã sẵn sàng, tự khôi phục selection từ settings (3005/3003).
- `InitializeScanner()`: nếu `GetMarketLocations()` rỗng → giữ nguyên, chờ sự kiện; không xoá
  lựa chọn đang có.
- `GetSelectedMarketId()`: fallback **parse số** — nếu chuỗi chọn là "3005"/"3003" vẫn resolve
  được ngay cả khi tên FriendlyName chưa khớp.

## 4. File chạm
- `AlbionDataAvalonia/Locations/AlbionLocations.cs`
- `AlbionDataAvalonia/ViewModels/FlipProfitViewModel.cs`

## 5. Build & Compliance
- Build: **0 Error** (sau khi stop app PID đang khoá DLL — lỗi MSB3027 quen thuộc).
- Compliance: vẫn **chỉ đọc cache thụ động, không gọi mạng, không upload**. Event thuần trong
  process, không thêm endpoint.