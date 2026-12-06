# S84 · `player_card` — Hồ sơ người chơi khác (P2–P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D01-Detail §9 (hồ sơ công khai), D12.39 (chỉ huy hiệu thời đại), D14.17 và D14.41 (không lộ dữ liệu riêng), D16.12 và D16.38 (trạng thái hoạt động thô), [CH06](../../08-Chat/CH06-Friends.md) (bạn bè, chặn, quyền riêng tư), CH.07 (cùng khu vực), CH.40 (không tìm theo tên). Thao tác: `UI_player_card_open`, `UI_player_card_add_friend`, `UI_player_card_invite_alliance`, `UI_player_card_visit`, `UI_player_card_block`, `UI_player_card_report`.

Một thẻ dùng chung cho **mọi lối** chạm vào tên hoặc avatar của người khác. Thẻ bạn bè `friend_card` ([CH06 §4](../../08-Chat/CH06-Friends.md#4-thẻ-bạn-bè-friend_card-cw22)) là biến thể `relation = friend` của thẻ này.

## 1. Luật hiển thị lấy từ dữ liệu

| Mục | Giá trị |
|---|---|
| Lớp | L4, hộp giữa màn 480 × 360 dp (K6 rộng), nền mờ 60% |
| Được hiện | Tên thủ lĩnh, avatar (mẫu thủ lĩnh), cấp thủ lĩnh, danh hiệu đang đeo (nếu không ẩn), 2 ô mỹ phẩm, huy hiệu thời đại, liên minh (tên + thẻ + vai trò), cấp Nhà chính |
| Hiện theo ngữ cảnh | Hạng đột kích (khi mở từ đột kích, bảng xếp hạng); điểm giải đấu (khi mở từ giải đấu); đóng góp hội (khi cùng hội); "Bạn bè từ dd/mm" (khi là bạn) |
| Trạng thái hoạt động | Chỉ khi quyền riêng tư cho phép (CH06 §6): "Đang chơi", "x phút trước", "x giờ trước", "> 1 ngày". Không bao giờ giờ chính xác |
| **Không bao giờ hiện** | Tài nguyên, số dư bảo vệ, kim cương, danh sách rồng chi tiết, gen, cây nghiên cứu, UID đầy đủ, thiết bị, vị trí, khiên còn bao lâu |
| Định danh | Thẻ nhận `player_ref` (mã mờ theo ngữ cảnh, như `uid_ref` của CH06), không nhận UID |
| Khu vực | Chỉ mở được người cùng `region_profile`; khác khu vực thì lối vào không có nút (CH.07) |
| Tài khoản đã xóa / đang xóa | Thẻ chỉ hiện "Người chơi không còn tồn tại", không nút |

## 2. Lối vào

| Từ | Phần tử chạm | `context` gửi kèm |
|---|---|---|
| Tin chat (mọi kênh) | `chat_menu.profile` (CH02) | `chat` |
| Danh sách thành viên hội | Dòng thành viên (S73 tab Thành viên) | `alliance` |
| Danh sách bạn bè | `social.friends.row` | `friend` |
| Thẻ đảo trên bản đồ | `mapisland.profile` (S87 §5) | `map` |
| Thẻ đối thủ đột kích | Tên trên thẻ (S80 bước 1) | `raid_candidate` |
| Báo cáo trận (hộp thư tab Báo cáo) | Tên đối thủ | `battle_report` |
| Bảng xếp hạng đột kích, giải đấu | Dòng xếp hạng | `leaderboard` |
| Đội hình đối thủ | `lineup.owner` (S85) | `lineup` |

## 3. Bố cục (W72)

```
┌──────────────────────────────────────────────── 480 ┐
│ [Avatar 96]  Tên thủ lĩnh               [×]         │
│              Cấp 32 · "Người khai hoang"            │
│              [Thẻ] Tên liên minh · Phó              │
│              ● Đang chơi                            │
│──────────────────────────────────────────────────── │
│ [Huy hiệu thời đại II] [Nhà chính 14] [Mỹ phẩm][Mỹ] │
│ Ngữ cảnh: Hạng đột kích 1.284 · Bạc II              │
│──────────────────────────────────────────────────── │
│ [Xem đảo]  [Kết bạn]  [Mời vào hội]      [⋯]        │
└─────────────────────────────────────────────────────┘
```

## 4. Phần tử

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `pcard.avatar` | C-04 | Avatar thủ lĩnh + khung mỹ phẩm | 96 | TT | — | — |
| `pcard.name` | chữ | Tên thủ lĩnh (`type.title`) | 26 sp | TG | Tên bị ẩn do kiểm duyệt: "Thủ lĩnh #{4 ký tự}" | Giữ: sao chép tên |
| `pcard.level_title` | chữ | "Cấp {n} · {danh hiệu}" | 16 sp | TG | Không danh hiệu: chỉ cấp | — |
| `pcard.alliance` | chip + chữ | "[{thẻ}] {tên hội} · {vai trò}" | 16 sp | TG | Không hội: ẩn dòng | Mở hồ sơ hội (S73, chế độ xem) |
| `pcard.presence` | chấm + chữ | Trạng thái thô | 12 sp | TG | Ẩn theo quyền riêng tư | — |
| `pcard.badges` | hàng 4 ô | Huy hiệu thời đại · Nhà chính {n} · 2 ô mỹ phẩm | 64 mỗi ô | giữa | Ô mỹ phẩm trống: ẩn | Giữ: tên huy hiệu |
| `pcard.context` | chữ | Một dòng theo ngữ cảnh (§1) | 16 sp | giữa | Không có: ẩn | — |
| `pcard.visit` | C-01b | "Xem đảo" | 48 | dưới trái | Ẩn khi không đủ quyền (§5) | `UI_player_card_visit` → `island_visit` |
| `pcard.friend` | C-01b | "Kết bạn" / "Đã gửi lời mời" / "Bạn bè ✓" | 48 | dưới | Ẩn: khách, người kia chặn lời mời; khóa: đã gửi | `UI_player_card_add_friend` |
| `pcard.invite` | C-01b | "Mời vào hội" | 48 | dưới | Chỉ khi mình có quyền mời (D16.06), người kia chưa có hội, NC ≥ 5 | `UI_player_card_invite_alliance` |
| `pcard.message` | C-02 | 💬 | 48 | dưới | Chỉ khi là bạn và cả hai cho nhắn riêng | Mở hội thoại riêng (CH02) |
| `pcard.more` | C-02 | ⋯ → Chặn · Báo cáo | 48 | DP | — | Menu |
| `pcard.close` | C-02 | × | 48 | TP | — | Đóng |

Nút chính không có: thẻ chỉ để **xem**, mọi nút đều là nút phụ cùng cấp. Tối đa 3 nút hiện cùng lúc ở hàng dưới, phần còn lại vào ⋯.

## 5. Quyền "Xem đảo"

| Quan hệ | Xem đảo |
|---|---|
| Bạn bè | Có |
| Cùng liên minh | Có |
| Đối thủ đột kích (đang trong bước chuẩn bị) | Không qua thẻ này; đã có ảnh bố cục ở S80 |
| Người lạ (chat thế giới, bảng xếp hạng) | Không (D15.39: không công khai đảo ngoài nhu cầu gameplay) |

Thiết lập mới trong tab **Quyền riêng tư** (CH06 §6): "Ai được xem đảo của bạn: Bạn bè và liên minh · Chỉ liên minh · Không ai". Mặc định "Bạn bè và liên minh"; dưới 18 tuổi mặc định "Chỉ liên minh".

## 6. Luồng

1. Chạm tên/avatar → mở thẻ với **khung xương** (C-26) ngay, đồng thời `UI_player_card_open` (`player_ref`, `context`).
2. Dữ liệu về (≤ 1 KB) → điền thẻ. Lưu đệm 60 giây theo `player_ref`; mở lại trong 60 giây không gọi mạng.
3. Chặn → C-15 "Chặn {tên}? Bạn sẽ không thấy tin của họ và họ không gửi được lời mời cho bạn." → `chat.block` → thẻ đóng, toast "Đã chặn".
4. Báo cáo → hộp chọn lý do (Tên không phù hợp · Mạo danh · Quấy rối · Khác + ô ghi chú 200 ký tự) → `chat.report` với `target_type = profile`, có ô tích "Chặn luôn người này".

## 7. Trạng thái và lỗi

| Trạng thái | Hiển thị |
|---|---|
| Đang tải | Khung xương avatar + 3 dòng |
| Mất mạng | Nếu có đệm: hiện đệm, nút ghi khóa "Chờ mạng"; không đệm: "Cần kết nối để xem hồ sơ" |
| `TARGET_INVALID` | "Người chơi không còn tồn tại" |
| `ROLE_FORBIDDEN` | Nút bị từ chối biến mất, toast "Người này đã tắt mục này" |
| `REGION_LOCKED` | Không mở thẻ (lối vào không có ở khác khu vực) |
| Người đã chặn mình | Thẻ hiện bình thường phần công khai, không nút Kết bạn/Nhắn (không báo là bị chặn) |

## 8. Dữ liệu

`UI_player_card_open` → `profile.get_public(player_ref, context)` trả:
`display_name`, `avatar_model`, `cosmetic_slots[2]`, `leader_level`, `title_id?`, `era_badge`, `hq_level`, `alliance {name, tag, role}?`, `presence?` (đã lọc quyền), `context_line?` (hạng, điểm), `relation` (none · friend · alliance · blocked_by_me), `can {visit, friend, invite, message}`.
Máy chủ tính sẵn `can.*`; client không tự suy quyền.

## 9. Chấp nhận

1. Không trường nào ở danh sách "Không bao giờ hiện" có trong phản hồi `profile.get_public` (kiểm bằng schema).
2. Mọi lối ở §2 mở cùng một thẻ; `friend_card` dùng chung thành phần.
3. Không có ô tìm người chơi theo tên ở bất kỳ đâu (CH.40).
4. Nút không đủ quyền thì **ẩn**, không hiện khóa (D21.31), trừ "Đã gửi lời mời".
5. Mở thẻ từ chat thế giới không lộ cấp độ quan hệ của người kia với người khác.
