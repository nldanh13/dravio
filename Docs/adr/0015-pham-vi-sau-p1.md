# 0015. Làm tiếp các giai đoạn sau P1, bật bằng cờ máy chủ

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-24
- Phạm vi: `Backend/IslandServer/`, `Backend/Shared/`, `Client/`

## Bối cảnh
[CURRENT](../CURRENT.md) §2 tắt P2, P3 và P4 cho tới khi người dùng duyệt mở. Ngày 24/12/2026 chủ dự án quyết định: "phạm vi toàn bộ dự án, chứ không phải mỗi P1".

## Quyết định
- Được viết và merge tính năng P2, sau đó P3 và P4, theo thiết kế trong GDD và số liệu trong `GameData/`.
- Mỗi tính năng có một cờ máy chủ riêng, mặc định tắt: `DRAVIO_EXPEDITIONS`, `DRAVIO_SURVIVAL`, `DRAVIO_RESEARCH`, `DRAVIO_DECORATIONS`, `DRAVIO_GENETICS`, `DRAVIO_STORY`, `DRAVIO_EVOLUTION`, `DRAVIO_ACHIEVEMENTS`, `DRAVIO_EVENTS`, `DRAVIO_FORGE`, `DRAVIO_SCROLLS`, `DRAVIO_WEEKLY`, `DRAVIO_FESTIVALS`, `DRAVIO_LAYOUTS`, `DRAVIO_MASTERY`, `DRAVIO_STATUSES`, `DRAVIO_EVOLUTION_E2` (chỉ có tác dụng khi `DRAVIO_EVOLUTION` cũng bật), `DRAVIO_EVOLUTION_E3` (chỉ có tác dụng khi `DRAVIO_EVOLUTION_E2` cũng bật; Duy Anh duyệt mở bậc ba với hình tạm ngày 25/12/2026; EX và Primordial vẫn khóa; phần thưởng `PVE_DAILY_SCALE` đi cùng cờ này), `DRAVIO_EVOLUTION_REWARDS` (chỉ có tác dụng khi `DRAVIO_EVOLUTION` cũng bật; Duy Anh duyệt ngày 26/12/2026; thưởng một lần cho mỗi hình E1 đến E3 theo `EVOLUTION_CODEX` và một lần cho mỗi bậc theo `EVOLUTION_MILESTONES`, hình đạt trong lúc cờ tắt thì không được thưởng bù), `DRAVIO_EVOLUTION_BRANCH` (chỉ có tác dụng khi `DRAVIO_EVOLUTION` cũng bật; Duy Anh duyệt ngày 26/12/2026; đổi sang nhánh kia cùng bậc và dùng Tinh hoa tiến hóa mở thêm tối đa 3 lượt mỗi rồng, theo D08-Detail §5 và §6; chưa có mua lượt bằng kim cương, chưa có hoàn nguyên), `DRAVIO_HISTORY`, `DRAVIO_SKILL_SETS`, `DRAVIO_MEMORIES`. Hàng chờ xây (D04.34) đi cùng `DRAVIO_RESEARCH` vì ba nghiên cứu mở rộng nó. Chuyên môn công trình (D04.31) cũng đi cùng cờ này vì nghiên cứu mở nó. Xong miễn phí dưới ngưỡng (D04.28) thuộc P1 nên việc xây luôn có, không cần cờ. Phiên P1 kín (`--island-p1`, `--room-p1`) luôn tắt tất cả.
- Tắt cờ chỉ chặn lệnh mới. Việc đang chạy vẫn kết thúc và người chơi giữ những gì đã có.
- Không bán hoặc trừ tài nguyên cho thứ máy chủ chưa áp dụng. Nút nghiên cứu chưa có hiệu ứng trong game thì chưa nghiên cứu được.
- `CURRENT.md` và các tệp ghim trong `GameData/p1-freeze.json` giữ nguyên từng byte: chúng vẫn mô tả đúng hồ sơ P1. ADR này chỉ thay câu "đang tắt P2, P3, P4" đối với việc viết mã.
- Ngày 25/12/2026 chủ dự án duyệt hai bộ kỹ năng lưu sẵn mà CURRENT §3 (Skill / D10) đang chặn: `skill.template_save` và `skill.template_apply`, sau cờ `DRAVIO_SKILL_SETS`. Miễn phí, chỉ áp khi rồng ở trên đảo, không tự đổi bộ.
- Kỷ niệm của từng rồng (D05.49), sau cờ `DRAVIO_MEMORIES`: chỉ ghi mốc lớn và số trận thắng, không có lệnh mới, không đổi chỉ số. Danh hiệu "Cựu binh" (D05.48) chỉ là chữ; phần cộng tới 2% mà tài liệu đề xuất chưa làm.
- Xoay công trình và trang trí (S24 §2.1, D21.08): `building.move`, `decor.move`, `decor.place` nhận thêm `rot` 0, 90, 180 hoặc 270. Chỉ đổi cách nhìn và thuộc phần dời công trình đã có, nên không có cờ riêng. Bản lưu v41 chỉ khi có trang trí hoặc bố cục đã xoay.

Chưa được duyệt và phải hỏi riêng: đổi số cân bằng, tiền thật, triển khai hoặc phát hành.

## Phương án đã loại
- Sửa thẳng `CURRENT.md` và ghim lại: làm hồ sơ P1 đang dùng để nghiệm thu mất mốc so sánh.
- Bật mặc định khi merge: bản P1 kín sẽ đổi luật giữa chừng.

## Hệ quả
- Snapshot đảo có phiên bản 5 khi đảo có nghiên cứu. Đảo chưa nghiên cứu vẫn ghi phiên bản cũ. Phiên bản 6 khi hàng chờ xây có việc. Phiên bản 7 khi có công trình đã chọn chuyên môn. Phiên bản 16 khi đảo đã có món trang trí. Phiên bản 17 khi có rồng, trứng mang tiềm năng riêng hoặc gen đang phân tích. Phiên bản 18 chỉ có trong bản gửi cho người chơi khi cốt truyện mở, không ghi xuống đĩa. Bản máy chủ cũ không mở được các tệp này.
- Mỗi tính năng cần test chạy cả khi cờ bật và khi tắt giữa chừng.

## Đừng gỡ nếu chưa
Chủ dự án thu hẹp phạm vi.

## Nguồn
[D12](../GDD-2.0/01-Gameplay/D12-Research-Detail.md), `Backend/Shared/Domain/State/ResearchState.cs`, `Backend/IslandServer.Tests/ResearchTests.cs`.
