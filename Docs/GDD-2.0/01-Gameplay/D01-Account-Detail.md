# D01 — Tài khoản và thủ lĩnh: đặc tả chi tiết

**Tài liệu bổ trợ cho [D01-Account.md](D01-Account.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D01.01–50, D01-LEADER-DESIGN và cải tiến D01.02 thành luồng, dữ liệu, lệnh máy chủ, giao diện và trường hợp biên. Con số là **baseline thử nghiệm** theo D20 và D24, cân chỉnh bằng playtest. Phần pháp lý chỉ là tóm tắt tài liệu công khai và **phải được luật sư xác nhận** trước khi phát hành (GEN-REGION-COMPLIANCE).

---

## 1. Mục tiêu trải nghiệm

| Mục tiêu | Cách D01 đáp ứng | Quyết định |
|---|---|---|
| Vào game trong vài giây | Chơi khách ngay, không form đăng ký | D01.01 |
| Không mất tiến trình | Tiến trình nằm trên máy chủ; nhắc liên kết nhẹ khi người chơi đã gắn bó | D01.02 |
| Thủ lĩnh là "mình" trên đảo nhưng không thành gánh nặng | Không HP, không ăn ngủ, không chỉ số; chỉ hiện diện và mỹ phẩm | D01.14–20, .26–40 |
| Người chơi trực tiếp chỉ huy | Không phó tướng, không điểm chỉ huy; chỉ huy bằng đội hình và chiến thuật đặt trước trận, không lệnh tay trong trận (DIR.01) | D01.31–35 |
| Tự hào và sưu tập | Danh hiệu vĩnh viễn, hồ sơ tối giản | D01.41–47 |

**Tham khảo**
- Unity Authentication khuyến nghị cho chơi ẩn danh để trải nghiệm đầu không có trở ngại, rồi nhắc liên kết **khi người chơi đã gắn bó**, ví dụ khi đạt một cấp hoặc khi mua lần đầu. D01.02 dùng mốc 24 giờ chơi hoặc nhà chính cấp 3.
- Việt Nam (theo bài viết phổ biến NĐ 147/2024, cần đối chiếu văn bản gốc):
  - Tài khoản game phải xác thực bằng số điện thoại di động Việt Nam.
  - Người dưới 16 tuổi cần cha mẹ hoặc người giám hộ đăng ký và đồng ý.
  - Người dưới 18 tuổi được chơi tối đa 60 phút cho mỗi game mỗi ngày, và tổng 180 phút cho mọi game của cùng doanh nghiệp.
  - Phải hiện cảnh báo thời gian chơi mỗi 30 phút.
  - Hệ quả: ở hồ sơ khu vực `vn`, chế độ "khách không xác thực" có thể không hợp lệ (xem §3).

---

## 2. Luồng tài khoản

~~~mermaid
flowchart TD
 A[Mở game lần đầu] --> B{Hồ sơ khu vực}
 B -->|global| C[Tạo tài khoản khách ẩn danh]
 B -->|vn| V[Xác thực số điện thoại; dưới 16 tuổi thì phụ huynh xác nhận]
 V --> C
 C --> D[Chọn mẫu thủ lĩnh nam/nữ, đặt tên]
 D --> E[Chơi: Hành trình đầu tiên D02]
 E --> F{24 giờ chơi hoặc nhà chính 3}
 F -->|đạt| G[Thẻ nhắc liên kết, không chặn]
 G -->|Liên kết| H{Tài khoản liên kết đã có dữ liệu?}
 G -->|Để sau 7 ngày| E
 H -->|Không| I[Gắn danh tính vào UID hiện tại, thưởng một lần]
 H -->|Có| J[So sánh hai bản, chọn bản giữ, xác nhận 2 bước]
 J --> K[Bản không chọn lưu ẩn 30 ngày rồi xóa]
 E --> L{Mở PvP, liên minh hoặc giao thương}
 L -->|chưa liên kết| G2[Yêu cầu liên kết trước khi vào]
~~~

### 2.1 Nhà cung cấp danh tính (đề xuất)
| Nền tảng | Liên kết | Ghi chú |
|---|---|---|
| Android | Google | |
| iOS | Apple, Google | Cần kiểm tra quy định đăng nhập của App Store: thường bắt buộc có Sign in with Apple hoặc lựa chọn tương đương khi đã có đăng nhập bên thứ ba |
| Mọi nơi | Email OTP (dự phòng) | Cho người không muốn dùng tài khoản nền tảng |

Supabase Auth hỗ trợ đăng nhập ẩn danh và liên kết danh tính; UID không đổi khi liên kết (D01.02).

### 2.2 Thẻ nhắc liên kết
- Điều kiện hiện: đã chơi đủ 24 giờ **hoặc** nhà chính đạt cấp 3. Không hiện trong trận, khi đang ấp hay tiến hóa, trong 60 giây đầu sau khi mở game, hoặc khi có hộp thoại khác đang mở.
- Tối đa 1 lần mỗi ngày. Bấm "Để sau 7 ngày" thì 7 ngày không hiện.
- Nội dung: "Liên kết để giữ đảo và rồng khi đổi máy" kèm quà liên kết (ví dụ 100 kim cương, một lần).
- Khi người chơi bấm vào PvP, liên minh hay giao thương: hiện hộp yêu cầu liên kết, không phải thẻ nhắc.

### 2.3 Xung đột khi liên kết
| Bước | Màn hình |
|---|---|
| 1 | Hai thẻ cạnh nhau: tên thủ lĩnh, cấp nhà chính, số rồng, kim cương, lần chơi cuối |
| 2 | Chọn một thẻ, rồi gõ "GIỮ" hoặc giữ nút 3 giây để xác nhận |
| 3 | Bản còn lại lưu ẩn 30 ngày; trong 30 ngày, liên hệ hỗ trợ để đổi lại |
- Kim cương đã mua ở bản bị bỏ **không gộp** sang bản giữ. Màn bước 1 cảnh báo rõ nếu bản bị bỏ có kim cương mua. Chính sách hoàn tiền thuộc D19/D23.

---

## 3. Hồ sơ khu vực của tài khoản (GEN-REGION-COMPLIANCE)

| Thuộc tính | `global` | `vn` (cần luật sư xác nhận) | `kr` (cần luật sư xác nhận) |
|---|---|---|---|
| Khách không xác thực | Có | Có thể không; xác thực số điện thoại khi đăng ký | Có |
| Xác minh tuổi | Tự khai | Tự khai và phụ huynh xác nhận nếu dưới 16 | Theo luật Hàn |
| Giới hạn giờ chơi dưới 18 tuổi | Không | 60 phút/ngày cho game này; cảnh báo mỗi 30 phút | Theo luật Hàn |
| Công bố xác suất | Theo Google Play/App Store | Có | Bắt buộc |
| Mô-đun có thể tắt | | Giao thương giữa người chơi (D17) | |

- Khu vực được gán **lúc tạo tài khoản** từ quốc gia của cửa hàng ứng dụng. Không đổi theo IP từng phiên, để tránh lách luật bằng VPN. Chỉ bộ phận hỗ trợ đổi được.
- Tài khoản bị giới hạn giờ chơi, khi hết giờ: lưu trạng thái, hiện màn hình "Hẹn gặp lại ngày mai" kèm giờ mở lại, rồi đăng xuất. Các tác vụ có thời gian (xây, ấp, nghiên cứu) vẫn chạy theo thời gian thực (D12.44).

---

## 4. Phiên chơi

| Tình huống | Xử lý |
|---|---|
| Đăng nhập máy B khi máy A đang chơi | Máy A nhận "Tài khoản đang được dùng ở thiết bị khác" và về màn chính; máy B tiếp tục. Không chơi đồng thời |
| Mất mạng dưới 30 giây | Thử kết nối lại im lặng; lệnh gửi lại cùng `request_id` |
| Mất mạng lâu hơn | Màn "Mất kết nối" có nút thử lại; không cho thao tác offline (D01.01) |
| Trở lại sau thời gian dài | Máy chủ tính lười các hệ có thời gian (D04, D11, D12) rồi mới trả trạng thái |
| Phiên bản app cũ | Bắt cập nhật khi phiên bản giao thức không còn được hỗ trợ |

Token phiên ngắn hạn, tự làm mới. Chi tiết chuyển phiên theo D23.

---

## 5. Thủ lĩnh trên đảo

### 5.1 Ngoại hình (D01.06–10)
Có hai mẫu, nam và nữ, cùng tỷ lệ cơ thể, cùng hoạt ảnh và không khác gì về gameplay. Ngoại hình và trang phục mặc định là cố định; chỉ đổi qua hai ô mỹ phẩm (§8). Tên thủ lĩnh dài 3–16 ký tự, được lọc từ cấm; đổi tên lần đầu miễn phí, các lần sau theo D19.

### 5.2 Hành vi tự động (D01.11–20)
| Trạng thái | Tỷ trọng đề xuất | Ví dụ |
|---|---:|---|
| Đi dạo giữa các điểm quan tâm | 40% | Đường đi, quảng trường, bờ đảo |
| Ghé công trình đang hoạt động | 25% | Đứng nhìn công trình đang xây, nông trại đang thu hoạch |
| Giao lưu với rồng gần đó | 20% | Vẫy tay, rồng con chạy theo vài bước |
| Đứng nghỉ, ngắm cảnh | 15% | |

- Chỉ là hoạt ảnh trên máy, máy chủ không lưu vị trí (D01.48).
- Rồng đang ngủ, đang ăn hay đang làm việc không bị gián đoạn; giao lưu chỉ chọn rồng đang rảnh.
- Người chơi chạm vào thủ lĩnh thì mở hồ sơ (D01.47). Chạm vào một chỗ trên đảo **không** ra lệnh cho thủ lĩnh đi tới, vì người chơi ra lệnh trực tiếp cho công trình và rồng.
- Hiệu năng: ngoài camera thì không mô phỏng; hoạt ảnh và LOD theo D01.49.

---

## 6. Tiến trình thủ lĩnh (D01.21–27, D20.05–06, D24.24)

| Thông số | Giá trị |
|---|---|
| Trần cấp lúc ra mắt | 50 (D20.05) |
| EXP để lên từ cấp n sang n+1 | `floor(200 × n^1,25)` (D24.24) |
| Tổng EXP từ cấp 1 đến cấp 50 | 577.648 |
| Lợi ích cấp | Chỉ để thể hiện và làm điều kiện cho danh hiệu, nhiệm vụ hay mỹ phẩm. Không có chỉ số (D01.26, D20.50) |
| Đạt trần | Thanh EXP hiện "Tối đa"; EXP dư không lưu, nhiệm vụ vẫn trao phần thưởng khác (D20.06) |
| Mở trần mới | Giữ cấp, EXP tích lại từ 0 ở cấp hiện tại, không tự lên cấp |

**Bảng EXP**
| Cấp n → n+1 | EXP cần | Tổng tích lũy |
|---|---:|---:|
| 1 → 2 | 200 | 200 |
| 2 → 3 | 475 | 675 |
| 3 → 4 | 789 | 1.464 |
| 4 → 5 | 1.131 | 2.595 |
| 5 → 6 | 1.495 | 4.090 |
| 9 → 10 | 3.117 | 14.052 |
| 10 → 11 | 3.556 | 17.608 |
| 14 → 15 | 5.416 | 36.432 |
| 19 → 20 | 7.933 | 70.986 |
| 20 → 21 | 8.458 | 79.444 |
| 29 → 30 | 13.459 | 180.231 |
| 39 → 40 | 19.492 | 347.634 |
| 49 → 50 | 25.928 | 577.648 |

**Ngân sách EXP mỗi ngày**, cho người chơi đều đặn khoảng 4 phiên/ngày:
| Nguồn | EXP/ngày | Ghi chú |
|---|---:|---|
| Nhiệm vụ ngày (5 mục, hoàn thành 3 mở rương, D20) | 2.200 | 5 × 300 EXP, rương 700 EXP |
| Nhiệm vụ chính | ~600 | Tuần đầu ~2.600/ngày, giảm dần |
| Thành tựu | ~300 | Trung bình |
| **Tổng** | **~3.100** | Tuần đầu ~5.100 |

| Mốc | Ngày chơi | EXP cần |
|---|---:|---:|
| Cấp 5 | 1 | 2.595 |
| Cấp 10 | 3 | 14.052 |
| Cấp 20 | ~18 | 70.986 |
| Cấp 30 | ~54 | 180.231 |
| Cấp 40 | ~108 | 347.634 |
| Cấp 50 | ~180 | 577.648 |

Đường cong để người chơi lâu năm vẫn có mốc thể hiện; cấp không bao giờ là điều kiện sức mạnh.

---

## 7. Viễn chinh và điều khiển (D01.28–35)

| Quy tắc | Chi tiết |
|---|---|
| Đội | 1 đội chiến đấu mỗi tài khoản, 1–5 rồng. Thủ lĩnh không cần đi theo |
| Nhiệm vụ khác | Khai thác (tối đa 5 chuyến, D11.30), phòng thủ, thám sát, vận chuyển chạy độc lập, không dùng chung rồng cùng lúc |
| Lệnh | Nhóm: tấn công, rút, tập trung mục tiêu, đổi đội hình. Cá thể: di chuyển, mục tiêu, dùng kỹ năng chủ động |
| Tự động | Bật cho từng rồng hoặc cả đội. Kỹ năng chủ động dùng theo cấu hình hợp lệ. Không tự dùng vật phẩm, không tự mở chuyến mới |
| Ưu tiên | Lệnh tay ghi đè hành vi tự động trong 5 giây (đề xuất), sau đó quay lại tự động nếu đang bật |
| Chuỗi nhiệm vụ | Sau khi thắng có thể chọn nhiệm vụ kế tiếp nếu đội còn khỏe và vị trí hợp lệ |
| Thua | Cả đội mất khả năng chiến đấu thì về đảo ngay; không mất cá thể vĩnh viễn (D01.15). Hồi phục theo D06 |
| Đăng xuất | Đội hoàn thành nhiệm vụ hiện tại rồi dừng, không tự săn tiếp |

Chi tiết chiến đấu ở D13.

---

## 8. Mỹ phẩm (D01.36–40)

| Ô | Hiệu ứng | Điều kiện hiển thị |
|---|---|---|
| Cưỡi rồng | Thủ lĩnh hiện trên lưng một rồng trong đội viễn chinh | Phải **đang mang** mỹ phẩm. Có rồng hợp lệ: trưởng thành, kích thước phù hợp, không bị thương. Người chơi chọn rồng; nếu không chọn thì lấy rồng hợp lệ đầu tiên trong đội |
| Hiệu ứng kỹ năng | Đổi màu hoặc hạt của kỹ năng | Dùng được khi không cưỡi. Không đổi hình dạng vùng tác động, không che tín hiệu nguy hiểm |

- Rồng cưỡi vẫn là 1 trong 5, vẫn có thể bị tấn công; thủ lĩnh không bị tấn công.
- Thiết bị yếu tự giảm hạt (D01.49).
- Không có cấp, bộ, nâng cấp hay chỉ số. Nguồn và giá ở D19.

---

## 9. Danh hiệu và hồ sơ (D01.41–47)

| Nhóm | Ví dụ danh hiệu (tên tạm) | Điều kiện ví dụ |
|---|---|---|
| Tiến trình | "Người khai hoang" | Nhà chính 5 |
| Rồng | "Bạn của muôn loài" | Sở hữu 10 loài |
| Gen | "Nhà di truyền" | Phân tích 50 gen |
| Tiến hóa | "Người dẫn lối" | Tiến hóa 5 rồng |
| Chiến đấu | "Khiên của đảo" | Thủ thắng 50 trận |
| Khám phá | "Kẻ du hành" | Mở 10 vùng |
| Sưu tập | "Người giữ ký ức" | Đầy 1 trang bộ sưu tập |
| Liên minh, sự kiện | Theo D16, D20 | |
| Nghiên cứu | Danh hiệu thời đại (D12.22) | Hoàn thành một thời đại |

- Khi mở khóa: hiện toast nhỏ, thêm chấm đỏ ở hồ sơ. Phần thưởng nhận một lần, từng cái hoặc "Nhận tất cả". Tài nguyên luôn nhập thẳng kho vì kho không bao giờ đầy (phần trên ngưỡng bảo vệ có thể bị cướp). Hạn thư theo [D11-Detail §6.1](D11-Economy-Detail.md).
- Hiển thị tối đa 1 danh hiệu, có thể ẩn. Sở hữu vĩnh viễn.
- Hồ sơ công khai gồm: tên, avatar, mẫu, cấp, danh hiệu đang hiện, hai ô mỹ phẩm, huy hiệu thời đại (D12.39). Không hiện tài nguyên, rồng chi tiết hay cây nghiên cứu.

---

## 10. Dữ liệu

| Bảng | Cột chính |
|---|---|
| `player_profiles` | player_id (UID), region_profile, created_at, linked (bool), link_reward_claimed, age_band, parental_consent_at |
| `player_identities` | player_id, provider, provider_uid, linked_at |
| `player_sessions` | player_id, device_id, session_id, started_at, last_seen_at |
| `playtime_daily` | player_id, date (giờ khu vực), seconds (chỉ cho tài khoản bị giới hạn) |
| `leader_profiles` | player_id, name, template (m/f), level, exp, displayed_title_id |
| `cosmetic_definitions` | id, slot (mount/vfx), asset_key |
| `leader_equipment` | player_id, slot, cosmetic_id, mount_dragon_id |
| `title_definitions` | id, group, condition, reward |
| `player_titles` | player_id, title_id, unlocked_at, reward_claimed_at |
| `account_archive` | archived_player_id, kept_player_id, archived_at, purge_at (30 ngày) |

---

## 11. Lệnh máy chủ

| Lệnh | Kiểm tra | Lỗi |
|---|---|---|
| `account.link(provider, token)` | Token hợp lệ; danh tính chưa thuộc UID khác | `IDENTITY_IN_USE` → mở luồng xung đột |
| `account.resolve_conflict(keep_uid, confirm)` | Hai UID thuộc cùng người yêu cầu; có xác nhận | `CONFIRM_REQUIRED` |
| `leader.rename(name)` | Độ dài, từ cấm, lượt đổi miễn phí hoặc chi phí | `NAME_INVALID`, `INSUFFICIENT` |
| `leader.equip(slot, cosmetic, dragon?)` | Sở hữu mỹ phẩm; rồng hợp lệ nếu là ô cưỡi | `NOT_OWNED`, `MOUNT_INVALID` |
| `title.display(title_id or null)` | Sở hữu danh hiệu | `NOT_OWNED` |
| `title.claim(ids)` | Chưa nhận | `ALREADY_CLAIMED` |

Mọi lệnh có `request_id` chống gửi lặp (D01.50).

---

## 12. Trường hợp biên

1. **Gỡ app khi chưa liên kết**: mất quyền truy cập. Màn cài lại có dòng "Khôi phục qua hỗ trợ" với UID nếu người chơi có lưu. Đây là lý do có thẻ nhắc.
2. **Liên kết Google ở máy A, rồi đăng nhập Google ở máy B đang có tài khoản khách khác**: luồng xung đột §2.3.
3. **Rồng cưỡi bị thương hoặc rời đội**: thủ lĩnh tự xuống; mỹ phẩm vẫn trang bị và sẽ hiện lại khi có rồng hợp lệ.
4. **Đổi rồng cưỡi giữa trận**: không cho; chỉ đổi khi đội đang ở đảo.
5. **Danh hiệu có điều kiện "giữ hạng"**: không tồn tại (D01.45). Danh hiệu theo mùa vẫn được giữ vĩnh viễn sau mùa.
6. **Tài khoản `vn` dưới 18 tuổi đang trong trận khi hết giờ**: cho kết thúc trận hiện tại (tối đa 3 phút) rồi mới đăng xuất. Thời gian thêm này vẫn tính vào giới hạn. Cần luật sư xác nhận.
7. **Hai thẻ nhắc trùng ngày**: chỉ hiện một.
8. **Nhận thưởng danh hiệu khi tài nguyên đã trên ngưỡng bảo vệ**: vẫn nhập thẳng kho, không qua hộp thư, không mất.

## 13. Kiểm thử chấp nhận
- Liên kết giữ nguyên UID; quà liên kết chỉ nhận một lần, kể cả khi hủy liên kết rồi liên kết lại.
- Xung đột: bản không chọn khôi phục được trong 30 ngày, bị xóa sau 30 ngày.
- Đăng nhập máy B thì máy A bị đá ra trong 5 giây.
- Hồ sơ `vn`: không tạo được tài khoản nếu chưa xác thực số điện thoại (nếu luật sư xác nhận); dưới 18 tuổi bị đăng xuất sau 60 phút, có cảnh báo ở phút 30.
- Thủ lĩnh không có HP, không nhận sát thương, không chặn đường đi trong mọi màn.
- Trang bị mỹ phẩm cưỡi rồng không đổi chỉ số của đội (so sánh mô phỏng chiến đấu).
- EXP chỉ tăng từ nhiệm vụ và thành tựu; đạt trần thì không tích thêm.

## 14. Nguồn
- [Unity: Anonymous authentication and linking](https://docs.unity.com/authentication/anonymous-auth-and-linking)
- [Hệ thống pháp luật: trẻ em chơi game phải có số điện thoại cha mẹ xác thực (NĐ 147/2024)](https://hethongphapluat.com/phap-luat/chinh-sach-phap-luat/chinh-thuc-tre-em-choi-game-dung-mang-xa-hoi-phai-co-so-dien-thoai-cha-me-xac-thuc.html)
- [LSVN: Người dưới 18 tuổi không được chơi một game quá 60 phút/ngày](https://lsvn.vn/nguoi-duoi-18-tuoi-khong-duoc-choi-mot-game-qua-60-phut-ngay-a149774.html)
- [KPMG: Nghị định 147 về dịch vụ Internet](https://kpmg.com/vn/vi/home/phan-tich-chuyen-sau/2025/02/understanding-vietnam-new-internet-regulations.html)
