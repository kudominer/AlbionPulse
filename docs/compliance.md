# 🛡️ Albion Online Compliance & Ban-Risk Policy

> Tài liệu chính thức về chính sách tuân thủ và giảm thiểu rủi ro ban account của **AlbionPulse** (AlbionDataAvalonia).
> **Chủ sở hữu:** Chủ dự án. **Áp dụng cho:** mọi tính năng hiện tại và tương lai, mọi Agent/Leader làm việc trong dự án.

---

## 1. Mục tiêu

Loại bỏ tối đa khả năng bị **SBI (Sandbox Interactive)** nghi ngờ, giảm tối đa rủi ro **ban account**, và hợp pháp hóa ứng dụng tối đa — trong khi vẫn duy trì chức năng thu thập dữ liệu cục bộ hữu ích.

## 2. Nguyên tắc nền tảng

Ứng dụng là một **công cụ đọc dữ liệu thụ động** (passive data reader) chạy **ngoài** tiến trình game:
- **KHÔNG** tương tác với client game (không inject, không hook, không đọc bộ nhớ).
- **KHÔNG** thay đổi hành vi game (không tự động hóa, không gửi lệnh).
- Chỉ **nghe** (listen) lưu lượng mạng đến/mà game của chính nó trao đổi với máy chủ.

## 3. Điều TUYỆT ĐỐI CẤM (red lines — không bao giờ vượt qua)

| # | Tính năng | Lý do |
|---|---|---|
| 1 | Inject / hook / đọc bộ nhớ tiến trình game (memory read/write, DLL injection, API hook) | Anticheat (BattlEye/EAC) phát hiện ngay → ban gần như chắc chắn |
| 2 | Tự động hóa hành động trong game (auto-click, auto-pickup, auto-trade, bot, macro thao tác) | Vi phạm trực tiếp ToS; gian lận lối chơi |
| 3 | Gửi / inject packet vào máy chủ game (spoof, forge, bypass, cheat) | Gian lận, vi phạm ToS nghiêm trọng |

## 4. Các hoạt động ĐƯỢC PHÉP (an toàn)

| Hoạt động | Cách làm an toàn |
|---|---|
| Bắt gói (sniff) | SharpPcap/Npcap ở chế độ **`DeviceModes.None`** (chỉ đọc, không inject), **giới hạn bởi filter port** game, **chỉ hoạt động khi game của chính app chạy** |
| Thu thập dữ liệu | Chỉ parse **dữ liệu chợ / sự kiện game công khai** (market, achievements, festivities) — **KHÔNG** thu thập login/password/token người chơi |
| Upload dữ liệu | **Opt-in** — mặc định **TẮT**, phải có cờ cấu hình rõ ràng, không gửi thông tin định danh cá nhân (PII) |

## 5. Rào chặn QC (Compliance Gate)

Khi **bất kỳ** Agent/Leader đề xuất tính năng có nguy cơ nhạy cảm:
1. **Đánh dấu RÀO CHẶN COMPLIANCE** trong prompt/plan.
2. **Hỏi chủ dự án trước** — KHÔNG tự ý làm.
3. Nếu chủ dự án chưa xác nhận an toàn → **KHÔNG làm**; thay vào đó **đề xuất phương án an toàn hơn**.

## 6. Vị trí áp dụng quy tắc

Quy tắc này được cắm vào:
- `AGENTS.md` (repo) — mục "Albion Online Compliance & Ban-Risk Policy".
- `C:\Users\User\.gemini\config\AGENTS.md` (Global Rules) — mục cùng tên.
- `docs/handoff/RULES_AGY.md`, `docs/handoff/RULES_OMP.md` — mục "Albion Compliance".
- Memory của Leader (Claude Code) — giữ bền vững mọi phiên.

## 7. Disclaimer

> AlbionPulse là công cụ thu thập dữ liệu cục bộ cho mục đích cá nhân. Sử dụng với ứng dụng và ToS của Sandbox Interactive là trách nhiệm của người dùng. Quyết định cuối cùng về việc có vi phạm hay không thuộc về SBI. Chúng tôi không cam kết đảm bảo tài khoản không bị ban.