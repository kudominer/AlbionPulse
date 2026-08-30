# 01_plan.md — Flip Maker Cross-Market Scanner (Data Layer)

**Agent:** AGY (data/backend)
**Ngày:** 2026-08-30
**Nhánh:** `feature/agent-agy`
**Worktree:** `albionpulse-wt-agy`

## Mục tiêu

Xây dựng tầng dữ liệu cho tính năng "Flip Maker — Bảng Chợ Cross-Market" (arbitrage mua/bán):
người dùng chọn 2 chợ (mặc định: mua ở **Black Market** id 3003, bán ở **Caerleon Market** id 3005),
so sánh chênh lệch giữa giá mua (buy order = `AuctionType.request`) và giá bán (sell order = `AuctionType.offer`)
của cùng một món đồ, sau khi trừ phí bán (6.5%), rồi liệt kê các cơ hội có lợi nhuận dương cao nhất.

## Compliance

- ⛔ KHÔNG bật lại bất kỳ upload nào (`Post/Put`). Mọi thứ chỉ **ĐỌC** dữ liệu capture thụ động từ sniffer.
- ⛔ KHÔNG inject/auto-click/đọc bộ nhớ game.
- ✅ Chỉ dùng `GetMarketOrdersSnapshot()` — bản sao bộ nhớ đã capture thụ động (đã hợp lệ).
- Service `MarketArbitrageService` KHÔNG gọi mạng, KHÔNG ghi vào server.

## Phạm vi file (chỉ những file này)

1. `AlbionDataAvalonia/Network/Services/TradeService.cs` — mở rộng bộ nhớ market order.
2. `AlbionDataAvalonia/Network/Models/ArbitrageOpportunity.cs` — model kết quả (MỚI).
3. `AlbionDataAvalonia/Network/Services/MarketArbitrageService.cs` — service tính arbitrage (MỚI).
4. `AlbionDataAvalonia/Settings/UserSettings.cs` — 2 cấu hình location mua/bán.
5. `AlbionDataAvalonia/App.axaml.cs` — đăng ký DI singleton.

## NGHIÊM CẤM chạm

- ❌ `ViewModels/FlipProfitViewModel.cs`, `Views/FlipProfitView.axaml`, `Localization/Strings.*` (thuộc Omp).
- ❌ `docs/timeline.md`, `docs/handoff/**` (thuộc Leader).
- ❌ Không bật lại upload (`UploadSpecsToAfm` giữ hard-lock false).

## Kế hoạch triển khai

1. Mở rộng `TradeService`: event `OnMarketOrdersChanged`, snapshot `GetMarketOrdersSnapshot()`,
   nâng cap 500 → 5000, chuyển `Queue<MarketOrder>` → `ConcurrentDictionary<ulong, MarketOrder>` keyed theo `Id`.
   Giữ nguyên `AddMarketOrdersToCache(List<MarketOrder>)` và `GetMarketOrderFromCache(ulong)`.
2. Tạo `ArbitrageOpportunity.cs`.
3. Tạo `MarketArbitrageService.cs`: `Compute(int buy = 3003, int sell = 3005)`.
4. Thêm settings.
5. Đăng ký DI.
6. Build → tài liệu → commit.
