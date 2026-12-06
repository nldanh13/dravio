# H08 — Vấn đề chung khi lập trình UI

**Thuộc [bàn giao lập trình](README.md).** Áp dụng cho mọi màn. Nguồn luật: [UX05](../UX05-Design-System.md), [UX06](../UX06-States-Feedback-Copy.md), [UX07](../UX07-Accessibility-QA.md), [LOCALIZATION](../../04-Business-LiveOps/LOCALIZATION.md), [KPI_ANALYTICS](../../03-Tech/KPI_ANALYTICS.md).

## 1. Định dạng

### 1.1 Số
| Chỗ dùng | Quy tắc | Ví dụ (vi) |
|---|---|---|
| HUD (C-03) | < 10.000: đủ, nhóm nghìn theo locale; ≥ 10.000: một chữ số thập phân + K; ≥ 1.000.000: + M | 9.850 · 12,4K · 1,2M |
| Danh sách, giá, sổ tài nguyên | Luôn đủ, nhóm nghìn | 12.450 |
| Số lượng vật phẩm | "×" + số; ≥ 10.000 rút gọn như HUD | ×12 · ×12,4K |
| Phần trăm | Số nguyên nếu tròn, không thì một chữ số thập phân | 40% · 12,5% |

Rút gọn làm **tròn xuống** (không hiện 10,0K khi có 9.999). Một hàm duy nhất `Fmt.Number(value, style)` dùng cho mọi nơi.

### 1.2 Thời gian
| Loại | Quy tắc | Ví dụ |
|---|---|---|
| Đếm ngược (C-13) | ≥ 1 ngày "1n 4g"; ≥ 1 giờ "4g 12p"; < 1 giờ "12:05" | Cập nhật 1 lần/giây, một bộ đếm chung cho cả màn |
| Giờ đồng hồ | Giờ máy người chơi, 24 giờ (vi) | "Đầy lúc 14:20" |
| Ngày | `dd/MM` cùng năm, `dd/MM/yyyy` khác năm | 06/12 |
| Reset ngày/tuần | 00:00 UTC, hiển thị đổi sang giờ máy | "Làm mới sau 3g 12p" |

Mọi "now" = giờ máy + `clock_offset_ms` (H02 §2). Không dùng giờ máy thô.

### 1.3 Xác suất
Luôn kèm "không đảm bảo" ở màn có random (UX06 §6.2). Tổng các dòng `breed.outcomes` hiển thị có thể lệch 100% do làm tròn: thêm chú thích "đã làm tròn" thay vì sửa số.

### 1.4 Kích thước
Khung tham chiếu 768 × 432 dp (H01). Đơn vị dp → px theo `Screen.dpi / 160`; chữ theo sp nhân hệ số phóng chữ `L:text_scale`. Vùng an toàn (tai thỏ, thanh điều hướng) lấy từ `Screen.safeArea`; HUD bám mép vùng an toàn, cảnh 3D tràn ra ngoài.

## 2. Bản địa hóa

- Mọi chữ qua khóa; câu có tham số tên (`{count}`, `{dragon_name}`), không ghép chuỗi.
- Quy ước khóa:
  - Chữ giao diện: `ui.<mã UX08>` (ví dụ `ui.island.main.todo`), lý do khóa `ui.reason.<code>`, lỗi `error.<ERROR_CODE>` (từ `C:error_catalog.message_vi`).
  - Nội dung catalog: `<loại>.<id>.name` / `.desc` (`dragon.DRG_002.name`, `quest.Q_014.desc`). Khi chưa có bản dịch, rơi về `name_vi` trong catalog.
- Chữ dài thêm 30%; nút không cắt chữ, cho xuống dòng tối đa 2 dòng, sau đó thu cỡ tới `type.caption`.
- Bảng chữ lưu trong repo (CSV/JSON), không lưu trong scene.

## 3. Tài sản (asset)

| Loại | Khóa | Nguồn |
|---|---|---|
| Mô hình công trình, trang trí, kẻ địch | `asset_key` | `C:buildings`, `C:decorations`, `C:enemies` |
| Mô hình rồng theo loài/hình thái/tuổi | `art_assets[owner_id = species_id hoặc form_id]` | `C:art_assets` |
| Biểu tượng vật phẩm | `icon_key` | `C:item_details` |
| Biểu tượng tài nguyên, nguyên tố, độ hiếm | `icon.resource.<id>`, `icon.element.<id>`, `frame.rarity.<id>` | Atlas UI chung |
| Âm thanh UI | `sound_cue_specs.json` | — |

Tải bằng Addressables theo nhóm: `ui_core` (luôn có), `island`, `dragons_<family>`, `combat`. Màn mở trước khi asset xong: hiện khung xương (C-26), không chặn.

## 4. Analytics

Sự kiện máy chủ (`job_*`, `resource_changed`, `dragon_hatched`, `pve_resolved`, `quest_claimed`, `diamond_spent`, …) do **máy chủ** ghi khi commit; client **không** gửi lại. Client chỉ gửi:

| Sự kiện | Khi nào | Trường thêm |
|---|---|---|
| `session_started`, `session_ended` | Vào/ra trước | `duration_s`, `foreground_s` |
| `screen_viewed` (đề xuất) | Mở màn L3/L4 | `screen_id`, `from` |
| `ui_tap` (đề xuất, lấy mẫu 10%) | Chạm phần tử có `ux_id` | `ux_id`, `screen_id` |
| `notification_opened` | Mở app từ push | `notification_type` |

Trường chung theo KPI_ANALYTICS §2 (`event_id`, `session_id`, `app_version`, `config_version`, …). Không gửi tên thủ lĩnh, số điện thoại hay chữ người chơi nhập.

## 5. Lỗi

- Mã lỗi từ biên nhận `status = rejected` → tra `C:error_catalog[id]` → `message_vi` (khóa `error.<id>`) + hành động `recovery`.
- Nơi hiện theo UX06 §1.1: tại chỗ / toast / banner / toàn màn. Bảng đầy đủ 59 mã ở [UX06 §2](../UX06-States-Feedback-Copy.md#2-bảng-lỗi-đầy-đủ).
- Mã lạ (không có trong catalog): toast chung "Có lỗi, đã làm mới dữ liệu" + gọi `session.delta`; ghi log kèm mã.
- Không hiện mã thô cho người chơi; mã nằm trong log và "Gửi báo lỗi".

## 6. Luồng chờ và biên nhận

```
Nút chạm → CommandBus.send(endpoint, payload)
  request_id = UUIDv4 mới, lưu vào PendingStore (sống qua khởi động lại app)
  envelope { request_id, session_epoch, config_version, expected_revision?, payload }
  nút → pending (khóa; > 1 s vòng xoay; > 10 s "Mạng chậm, thử lại", tự gửi lại CÙNG request_id)
Biên nhận committed → áp result vào kho, revision mới, xóa khỏi PendingStore → animation/toast
Biên nhận rejected  → §5; làm mới trạng thái liên quan
Mở lại app có lệnh trong PendingStore → gửi lại cùng request_id để lấy biên nhận gốc
```

- Một nút chỉ có **một** lệnh chờ; chạm lần hai khi đang chờ bị bỏ qua.
- Rời màn khi đang chờ: được phép; biên nhận về sau hiện toast.
- Thao tác xem trước không khóa màn; chỉ vùng kết quả hiện khung xương.
- Thao tác cục bộ (cài đặt, lọc, sắp xếp) không đi qua CommandBus.

## 7. Mất mạng và phiên

| Tình huống | Giao diện | Dữ liệu |
|---|---|---|
| Mất mạng < 30 giây | Banner C-19; nút ghi "Chờ mạng" và khóa | Kho giữ nguyên; đồng hồ vẫn chạy |
| Mất mạng ≥ 30 giây | Màn `offline_full` | — |
| Kết nối lại | Ẩn banner, toast "Đã kết nối" | `session.delta`; áp lặng lẽ |
| `SESSION_REPLACED` | `session_replaced` (L5) | Khóa mọi lệnh |
| `VERSION_MISMATCH` | Thanh nhỏ trên banner | Tải cấu hình mới, gửi lại lệnh một lần |

## 8. Cờ tính năng

- Nguồn: `S:flags` (bootstrap) → `FeatureGate.IsOn(key)`.
- Tắt: **không tạo node** lối vào (không disable, không chừa chỗ). Router từ chối điểm vào sâu tới màn tắt và mở `island`.
- Cờ đổi giữa phiên (delta): chỉ áp khi người chơi rời màn đang mở.
- Danh sách cờ và mô-đun: [H07 §1, §3](H07-Bind-P2-P4.md).

## 9. Danh sách dài, phân trang, hiệu năng

- Danh sách > 30 dòng dùng cuộn ảo hóa (tái dùng ô); áp cho đàn rồng, túi, thư, codex, nhiệm vụ, lịch sử.
- Máy chủ trả trang 50 (D23 §5); tải trang kế khi cuộn còn 10 ô cuối.
- Mô hình 3D trong danh sách: dùng ảnh chân dung chụp sẵn, không dựng mô hình.
- Ngân sách khung hình và bộ nhớ theo `C:perf_budgets`; ở hạng máy thấp tắt hiệu ứng hạt trên HUD.
- Đồng hồ: một `Ticker` 1 Hz cho mọi đếm ngược; không đặt coroutine mỗi ô.

## 10. Mã kiểm thử và tiêu chí nghiệm thu

- Mỗi node lá có thành phần `UxId` với giá trị = mã UX08 (ví dụ `island.main.todo`). Phần tử lặp thêm chỉ số: `hatch.slot[2]`.
- Kiểm thử UI tự động tìm node theo `ux_id`, không theo đường dẫn cây hay tên GameObject.
- Mỗi màn có ít nhất các ca:
  1. **Mặc định**: mọi phần tử trong bảng UX08 của màn tồn tại và hiện đúng dữ liệu từ kho giả (fixture).
  2. **Rỗng**: kho rỗng → trạng thái trống đúng câu.
  3. **Khóa**: mỗi lý do khóa trong cột "Trạng thái" → nút khóa + câu lý do.
  4. **Chờ / lỗi**: CommandBus giả trả chậm 2 s, 11 s, rejected với từng mã trong `error_codes` của thao tác.
  5. **Phóng chữ 200%** và **giảm chuyển động**: không cắt chữ, không chồng phần tử (UX07 §1).
  6. **Mất mạng**: nút ghi khóa, dữ liệu vẫn đọc được.
- Ca nghiệp vụ dùng chung với máy chủ ở `GameData/GCD-1.0/acceptance_cases.json`; ca UI tham chiếu mã ca đó khi trùng luồng.
- Kiểm tra đếm chạm theo [UX04](../UX04-User-Flows.md) bằng bộ ghi chạm trên bản dev.

## Thao tác liên tiếp trên đảo

Mọi lệnh ghi qua CommandBus. Lai, tiến hóa, đánh trận và mua hàng chờ biên nhận trước khi xác nhận kết quả. Khi vẽ đường, gom các ô trong một nét và hiển thị lớp xem trước ngay. Với dọn, ăn và thu hoạch, chỉ đánh dấu mục tiêu đang chờ, cho phép tiếp tục chọn mục tiêu độc lập. Máy chủ tuần tự hóa chi phí trên cùng tài khoản, kiểm tra từng mục và trả kết quả theo ID mục. Retry cùng payload và request_id trả cùng kết quả. Client đối soát từng mục, bỏ xem trước bị từ chối, chỉ cập nhật kho/thưởng từ biên nhận. Sau reconnect đọc lại trạng thái và biên nhận trước khi gửi lại.

## ERROR_L10N_V1
Tra error_catalog theo id → message_key `error.<CODE>` → vi/en theo locale, `K:err.*` chỉ alias UX; không parse message_vi. 112 bản dịch draft cần LQA, placeholder đồng nhất (legacy giờ → hours có kiểm conflict). Server trả code/params, client render text an toàn; giữ recovery và no_side_effect_on_rejection. [Đặc tả](../../00-Product/GAMEDATA-SCHEMA-V2.md).
