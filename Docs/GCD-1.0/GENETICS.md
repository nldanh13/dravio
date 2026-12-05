# C01–C06: danh mục rồng, gen và tiến hóa

Nguồn đọc: [families](../../GameData/families.json), [dragons](../../GameData/dragons.json), [loci](../../GameData/gene_loci.json), [founder genomes](../../GameData/founder_genomes.json), [breeding pairs](../../GameData/breeding_pairs.json), [genetic rules](../../GameData/genetic_rules.json), [evolutions](../../GameData/evolutions.json).

| ID | Loài | Họ | Nguyên tố nền | Vai trò | HQ mở | Độ hiếm nhận | Ấp phút |
|---|---|---|---|---|---:|---|---:|
| DRG001 | Rồng Mộc | F01 | wood | support | 1 | Common | 30 |
| DRG002 | Rồng Hỏa | F01 | fire | attack | 1 | Common | 30 |
| DRG003 | Rồng Thủy | F01 | water | support | 1 | Common | 30 |
| DRG004 | Rồng Rêu | F01 | wood | production | 2 | Common | 30 |
| DRG005 | Rồng Ngọc | F01 | earth | tank | 3 | Uncommon | 90 |
| DRG006 | Rồng Gió | F02 | wind | explore | 3 | Common | 30 |
| DRG007 | Rồng Tàn Tro | F02 | fire | attack | 4 | Uncommon | 90 |
| DRG008 | Rồng Sét | F02 | lightning | attack | 5 | Uncommon | 90 |
| DRG009 | Rồng Băng | F02 | ice | tank | 6 | Uncommon | 90 |
| DRG010 | Rồng Dạ Vũ | F02 | dark | explore | 8 | Rare | 180 |
| DRG011 | Rồng Đá | F03 | earth | tank | 2 | Common | 30 |
| DRG012 | Rồng Cát | F03 | earth | production | 4 | Common | 45 |
| DRG013 | Rồng Than Đá | F03 | fire | production | 5 | Uncommon | 90 |
| DRG014 | Rồng Tinh Thạch | F03 | earth | tank | 10 | Rare | 240 |
| DRG015 | Rồng Nham | F03 | fire | attack | 13 | Epic | 480 |
| DRG016 | Rồng San Hô | F04 | water | support | 3 | Common | 30 |
| DRG017 | Rồng Bùn | F04 | earth | production | 5 | Uncommon | 90 |
| DRG018 | Rồng Sóng | F04 | water | attack | 7 | Uncommon | 90 |
| DRG019 | Rồng Hàn Hải | F04 | ice | tank | 11 | Rare | 240 |
| DRG020 | Rồng Hải Uyên | F04 | dark | attack | 15 | Epic | 480 |
| DRG021 | Rồng Mây | F05 | wind | support | 4 | Common | 30 |
| DRG022 | Rồng Lân Quang | F05 | light | support | 6 | Uncommon | 90 |
| DRG023 | Rồng Trúc | F05 | wood | production | 8 | Uncommon | 90 |
| DRG024 | Rồng Ngân Lôi | F05 | lightning | attack | 12 | Rare | 240 |
| DRG025 | Rồng Huyền Dạ | F05 | dark | support | 18 | Epic | 480 |
| DRG026 | Rồng Lông Mềm | F06 | wind | explore | 3 | Common | 30 |
| DRG027 | Rồng Tuyết | F06 | ice | support | 6 | Uncommon | 60 |
| DRG028 | Rồng Bình Minh | F06 | light | attack | 9 | Rare | 180 |
| DRG029 | Rồng Vũ Bão | F06 | lightning | explore | 14 | Rare | 240 |
| DRG030 | Rồng Nhật Miện | F06 | light | tank | 20 | Legendary | 960 |

Gen founder chỉ server, không gửi client. Dữ liệu visual dùng phenotype; skill/element không tự thay khi tiến hóa. Giá trị gene làm chuẩn để tính work_stars; không cộng cả hai vào cùng stat. Trứng thứ hai đảm bảo giới phù hợp với rồng đầu (đề xuất tránh kẹt lai). Cùng họ: chọn loài bố/mẹ 50/50; cùng loài cố định, khác họ không có hybrid ở baseline. Chỉ các cá thể khác nhau, đủ tuổi và không chung tổ tiên gần. Mọi lần lai hợp lệ tạo đúng một trứng; kết quả seed cố định lúc bắt đầu. Loài chưa mở HQ không được nhận từ quest, lai chỉ từ bố mẹ sở hữu. Trần Legendary cho lai; EX riêng theo D08.

216 hình thái: 2 nhánh E1–E3 mỗi loài (180), 1 EX mỗi loài (30), 6 nhánh EX2 Nguyên Sơ ở DRG005/010/015/020/025/030 (mỗi họ một loài). EX2 cần EX trước, Mythic, gen ATK ≥8, huyết thống cổ, cấp 48, HQ25, ấn, vảy và lượt tiến hóa còn lại; thành công tăng lên Primordial, bảo hộ theo D08. Tên EX2 là node đặc biệt tiếp nối, không phải bậc thường mới. EX cần Legendary, gen ATK >=7, huyết thống cổ, ấn đặc biệt và E3; EX của Mythic mới có thể lên Primordial nếu đủ điều kiện. Huyết thống cổ: đề xuất 3 thế hệ có ít nhất 1 tổ tiên Legendary, không nhận bằng tiền thật; kiểm thử khả năng tiếp cận. Không ép mọi cá thể đạt EX. Bậc thường giữ rarity, size, skill, chủ đạo. Hủy/failed EX hoàn theo D08, pity không reset, không speedup. Các chỉ số mới chưa playtest.

Nguồn F2P gem: 10 mốc HQ tổng 1100 gem và 10 gem/tuần khi hoàn thành 5 bộ hoạt động ngày, cộng gem ban đầu và các nguồn đã có. Không đảm bảo người chơi có đủ ngay nếu đã tiêu vào thứ khác; cần test cân bằng trước release.
