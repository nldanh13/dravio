# UX10 — Camera và khung hình 2.5D (đề xuất)

**Thuộc [khung UX/UI](README.md).** **Trạng thái: đã chọn hướng (06/12/2026): giữ mô hình 3D, camera cố định góc 2.5D.** Thông số góc và ngưỡng là đề xuất, chốt khi thử trên máy thật. Rồng, công trình và cảnh vẫn là **mô hình 3D** (07-Animation, `art_assets.json`). "2.5D" ở đây nghĩa là **camera cố định góc**: nhìn chéo từ trên xuống, không xoay tự do, nên người chơi thấy một thế giới như tranh vẽ nghiêng. Ảnh 2D chỉ xuất sẵn cho những chỗ cần ảnh nhỏ (§5).

## 1. Vì sao giữ 3D thay vì xuất sprite

| Tiêu chí | 3D + camera 2.5D | Sprite 2D xuất từ 3D |
|---|---|---|
| Biến dị gen (màu, hoa văn, sừng, kích cỡ theo `species_phenotypes.json`) | Ghép lúc chạy bằng shader và blendshape, mọi tổ hợp đều có | Phải xuất trước từng tổ hợp; chỉ giữ được vài bảng màu |
| Số tài sản | 30 loài + 210 hình thái (`art_assets.json`), 10 clip mỗi rig | 240 mô hình × 3 tuổi × 8 hướng × 10 clip × ~20 khung ≈ 1,15 triệu ảnh, chưa tính màu |
| Dung lượng | Theo ngân sách LOD đã chốt (4.500/1.800/450 tam giác, texture ≤ 1024) | Vượt xa giới hạn tải về của Google Play |
| Hoạt ảnh | Giữ nguyên 07-Animation (marker, chuyển tiếp, LOD) | Mất chuyển tiếp mượt, nhìn nhảy khung |
| Hiệu năng máy thấp | Đã có kế hoạch (≤ 10 rồng animate đầy đủ, D21-Detail §7) | Nhẹ GPU hơn nhưng tốn RAM texture lớn |

## 2. Thông số camera theo cảnh

| Cảnh | Chiếu | Góc nghiêng | Hướng | Zoom | Xoay | Ghi chú |
|---|---|---|---|---|---|---|
| **Đảo** (L1) | Phối cảnh FOV hẹp 20° (gần trực giao, vẫn có chiều sâu nhẹ) | 50° so với mặt đất | Cố định, lưới đảo thành hình thoi (xoay 45°) | 3 mức liên tục: xa (cả đảo), vừa, gần (1 công trình 5×5 chiếm ~40% màn). Mở màn: giữa vùng đã xây, giữa mức vừa và gần (khoảng cách 46, nới tới mức vừa khi vùng đã xây rộng hơn 60% bề ngang màn) | Không | Toàn đảo ưu tiên công trình và zoom vào vùng chạm. Ở mức vừa/gần, rồng có mục tiêu chạm ≥ 48 dp. |
| **Trận PvE / đột kích** | Phối cảnh FOV 25° | 35° | Ngang, hai đội trái–phải | Cố định, không tự zoom (AN04 §5) | Không | Đủ 5 vs 5 trong khung |
| **Hồ sơ rồng, tiến hóa, nở** | Phối cảnh FOV 30° | 15° (gần ngang để thấy rõ dáng) | Rồng quay mặt 30° về phía camera | Cố định | Người chơi kéo để xoay mô hình (không xoay camera) | Render texture 30 FPS (AN04 §6) |
| **Thăm đảo** (S87) | Như đảo | Như đảo | Như đảo | Như đảo | Không | — |
| **Bản đồ thế giới** | Không 3D: ảnh 2.5D vẽ sẵn theo chunk (D15.05, [thiết kế bản đồ](screens/S72-world-map-design.md#10-hiệu-năng)) | — | — | 3 mức | Không | — |

Giá trị góc và FOV là điểm xuất phát để thử trên máy thật, chỉnh trong `ux_specs.json` khi chốt.

Ở mức toàn đảo, bỏ layer chọn rồng khỏi raycast chạm, kể cả impostor. Giữ va chạm gameplay độc lập. HUD và công trình nhận chạm trước nền. Nếu nhiều nhà quá sát để chọn chính xác, zoom vào cụm. Khi pinch kết thúc, bỏ sự kiện tap của cùng cử chỉ. Dùng hai ngưỡng vào/ra chế độ tổng quan để tránh đổi mục tiêu liên tục ở ranh giới. Danh sách đàn vẫn cho phép chọn cá thể.

## 3. Ánh sáng và bóng
- Một nguồn sáng hướng cố định từ trên–trái, hợp với góc camera; ngày đêm 120 phút chỉ đổi màu và cường độ (ART_BIBLE §4).
- Bóng dưới chân dùng **bóng đĩa** (blob) ở máy thấp và trung bình; bóng thật chỉ ở máy cao.
- Viền nhẹ (rim light) giúp rồng tách khỏi nền cỏ khi nhìn từ trên.

## 4. Lưu ý khi làm mô hình cho góc 2.5D
- **Nhìn từ trên là chính:** lưng, cánh, sừng và hoa văn lưng là phần người chơi thấy nhiều nhất; bụng ít thấy, được giảm chi tiết.
- **Bóng đen nhận ra từ trên–nghiêng ở zoom xa nhất** (ART_BIBLE §1): kiểm bằng ảnh chụp góc đảo 50°, không chỉ ảnh nhìn ngang.
- Tỷ lệ đầu và cánh hơi phóng to (chibi nhẹ) để đọc được ở 48 dp.
- Hướng chạy chủ yếu theo 4 hướng chéo của lưới thoi; quay đầu dùng lớp nhìn (AN04).

## 5. Ảnh 2.5D xuất sẵn hoặc chụp lúc chạy

| Dùng ở | Cách tạo | Lý do |
|---|---|---|
| Chân dung trong danh sách rồng, thẻ đội hình, Codex | Hiện ảnh loài ngay, xếp hàng chụp chân dung 256×256 trên thiết bị theo §6 | Mỗi cá thể có màu gen riêng nên không xuất trước được |
| Bóng loài "???" và loài chưa sở hữu trong Codex | Xuất sẵn theo loài/hình thái, màu gốc | Không phụ thuộc gen |
| Biểu tượng điểm trên bản đồ thế giới | Vẽ hoặc xuất sẵn | D15.05 |
| Rồng rất xa / đám đông sự kiện | Ảnh billboard xuất sẵn (AN09) | Chỉ khi cần |
| Ảnh đảo trên thẻ đảo (S88) | Hiển thị hình minh họa dùng chung theo skin. Bố cục thực chỉ tải khi mở S87 qua quyền thăm đảo. | S87 §1.2 |

## 6. Chống giật

Giật trên điện thoại đến từ vài nguồn cụ thể. Bảng dưới gom giới hạn đã có và phần camera 2.5D thêm vào.

| Nguồn gây giật | Giới hạn | Nguồn |
|---|---|---|
| Nhiều rồng chạy hoạt ảnh | ≤ 10 con gần camera chạy đủ tần số; còn lại 15 Hz hoặc 10 Hz; ngoài khung dừng | D21-Detail §7, AN05 |
| Mô hình nặng | LOD 4.500 / 1.800 / 450 tam giác; texture ≤ 1024 | `art_assets.json` |
| Bóng đổ | Bóng đĩa ở máy thấp và trung bình | §3 |
| Hiệu ứng hạt | ≤ 300 hạt, ≤ 20 hệ hạt | AN04 §4.3 |
| Nóng máy | Hạ độ phân giải trước, rồi hiệu ứng phụ, hoạt ảnh sau cùng. Bước độ phân giải đã có: `UI/World/WorldResolutionScaler.cs` + `Domain/Presenters/ResolutionPolicy.cs` (chỉ camera đảo, Vulkan; GLES giữ 100%) | AN09 (ADPF) |
| Màn toàn phần | Tắt camera đảo, 30 FPS | D21-Detail §7.2 |
| Cấp phát bộ nhớ khi kéo/zoom | 0 byte mỗi khung | D21-Detail |

**Camera cố định giúp thêm:**
- Không thấy chân trời và mặt dưới, nên cắt được nhiều đối tượng hơn và cảnh xa vẽ đơn giản.
- Ánh sáng cảnh đảo nướng sẵn (lightmap), chỉ rồng và công trình đang đổi nhận ánh sáng động.
- Khung nhìn có giới hạn biết trước, nên số rồng và công trình trên màn có thể chặn cứng.

**Ngân sách chụp chân dung (PORTRAIT_BUDGET_V1, khóa cứng):**

| Hạng máy | Chụp tối đa mỗi frame | Readback đang chạy tối đa | Cache đĩa LRU | Texture giữ trong RAM |
|---|---|---|---|---|
| Thấp (RAM 3 GB) | 1 | 1 | 24 MB | Chỉ thẻ đang thấy + 1 hàng đệm mỗi phía |
| Trung, cao | 2 | 2 | 64 MB | Chỉ thẻ đang thấy + 2 hàng đệm mỗi phía |

- Áp dụng cho danh sách rồng (S30, tối đa 40 rồng active), Khu bảo tồn (rồng preserved theo ROSTER_V1, tới 1.000 con), thẻ đội hình và Codex.
- **Cuộn nhanh thì dừng chụp:** khi tốc độ cuộn vượt ngưỡng (gợi ý 1.500 dp/s) hoặc đang fling, không xếp lượt chụp mới; thẻ hiện ảnh từ cache đĩa hoặc ảnh loài. Chụp lại khi danh sách đứng yên 150 ms, ưu tiên thẻ ở giữa khung nhìn.
- Hàng chờ chụp chỉ giữ thẻ đang thấy và vùng đệm; thẻ cuộn ra khỏi vùng này thì bị hủy khỏi hàng chờ.
- Đọc cache đĩa chạy ngoài luồng chính, giải mã tối đa 2 ảnh mỗi frame. Ảnh lưu nén (WebP hoặc ETC2), 256×256.
- Khóa cache: tài khoản + `dragon_id` + phiên bản ngoại hình + phiên bản asset. Đổi ngoại hình (lớn lên, tiến hóa, đổi màu) thì khóa đổi, ảnh cũ tự bị đẩy ra theo LRU.
- Chụp sẵn lúc rảnh: sau khi vào đảo và không có thao tác 2 giây, chụp trước tối đa 20 rồng active chưa có trong cache, vẫn theo ngân sách trên.
- Chấp nhận: trên máy thấp, cuộn nhanh danh sách 40 rồng và Khu bảo tồn 1.000 rồng không có frame nào trên 50 ms do việc chụp hoặc giải mã ảnh, đo theo `perf_budgets`.

Chân dung dùng một camera và RenderTexture tái sử dụng. Ưu tiên thẻ đang thấy, gộp yêu cầu trùng, giới hạn lượt chụp và readback theo bảng PORTRAIT_BUDGET_V1 ở trên. Dùng AsyncGPUReadback khi thiết bị hỗ trợ, giữ RT tới callback. Khi thiếu hỗ trợ hoặc đọc lỗi, dùng ảnh loài đã xuất. Không gọi ReadPixels đồng bộ lúc mở/cuộn danh sách. Lưu ảnh vào cache đĩa có hạn mức LRU theo tài khoản, cá thể, phiên bản ngoại hình và asset; chỉ giữ texture cho thẻ đang thấy. Kiểm tra khóa khi callback về để tránh gán nhầm thẻ đã tái sử dụng.

### 6.1 Rồng ở xa đổi sang ảnh (impostor)
- Ở mức zoom xa của đảo, rồng ngoài 10 con gần tâm màn hình đổi sang **ảnh 2D xuất sẵn theo 4 hướng chéo**, nhuộm theo màu gen chính lúc chạy (một tham số tint). Hoa văn và sừng riêng không hiện ở cự ly này.
- Ảnh dùng chung theo loài × hình thái × giai đoạn tuổi: 240 mô hình × 3 tuổi × 4 hướng × 1 tư thế đứng + 1 tư thế đi 2 khung ≈ 8.640 ảnh 128 px trong atlas nén, tải theo loài có trên đảo.
- Chuyển giữa 3D và ảnh bằng mờ dần 150 ms để không thấy "nhảy".
- Ở mức zoom vừa và gần, mọi rồng trong khung là 3D.
- Máy hạng cao có thể tắt impostor (cài đặt Hiển thị › Chất lượng Cao).

## 7. Chấp nhận
1. Trên màn ngang cao 360 và 412 dp, thử đảo 64×64 với 40 rồng đi ngang nông trại. Ở zoom xa, chạm nông trại chọn đúng nhà; chạm nền zoom vào vùng đó. Chỉ mức vừa/gần cho chọn từng rồng với vùng ≥ 48 dp.
2. Nhận ra đủ 6 họ rồng bằng bóng đen ở zoom xa nhất và góc 50°.
3. Không có nút hay cử chỉ xoay camera ở đảo và trận.
4. Chân dung chụp trên máy khớp màu với mô hình 3D của cùng cá thể.
5. Đảo 40 rồng, pan/zoom 2 phút trên máy hạng thấp: giữ khung hình theo D21-Detail §7.2.
6. Đổi 3D ↔ ảnh ở rồng xa không thấy giật hình hay đổi vị trí.
