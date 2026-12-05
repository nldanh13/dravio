# C01–C30 — quy ước triển khai

- C01–C06: families, dragons, evolutions; mỗi loài 2 nhánh E1–E3, giữ kích thước, skill, nguyên tố; EX chưa định nghĩa riêng trong lần này. Bộ gen và lai cụ thể bổ sung trong Genetics. C07–C08: elements, statuses, skills. Skill không có điều kiện nguyên tố. 8 skill mẫu giữ thông số D10; các skill mới có hiệu ứng cấp 1–5, engine cần map effect enum, target, cooldown. Không nâng skill bằng EXP.
- C09–C12: buildings, resources. Nhà chính theo bảng NUMBERS_BASELINE (giá làm tròn từ bảng trình bày, cần đối chiếu baseline.py trước import); farm đầu miễn phí, farm thứ hai trả giá thường. Học viện và phòng thủ tắt trong bản đầu; nhà thợ và đường không lên cấp. Không ép nghiên cứu trong core. Các bonus xây và bảo vệ theo D04/D11/D24.
- C13–C15: items, equipment, recipes; trứng riêng, cuộn học kỹ năng không phải sách nâng cấp. Gear chưa được mở mặc định; recipe chỉ bật khi có feature. Không có tiền tệ thứ bảy. C17–C20: enemies, bosses, pve; server resolve một lần, Unity replay, cap phần thưởng lặp toàn tài khoản; boss là NPC PvE đơn giản, không phải boss liên minh. Các chỉ số PvE cần simulation để đạt mục tiêu 30–90s.
- C22–C26: quests, achievements, decorations, island_skins. C23–24 nhiệm vụ thường ngày, danh hiệu và thành tựu mở ở P2. Quest cấp trứng, cuộn skill trong core là claim một lần, cần giới hạn inbox khi cap đàn, không mất tài sản. C26 decor thuần mỹ phẩm, không thay grid/collision.
- C16/C21/C27–C30: cây công nghệ, POI, UI, art/audio và mô phỏng bổ sung bằng catalog kế tiếp. Không tự ý mở các tính năng sau core.

## Các điểm cần giải quyết ưu tiên
- D02 tutorial detail cũ dùng 300 food/h nhưng bảng số liệu là 180; dùng 180 theo D24. Journey bước 10 Học viện xung đột DIR.04: core thay bằng xây mỏ vàng và mở thợ 3, phải rà sổ tài nguyên; P2 mới dùng Học viện. Nguồn trứng thứ hai chỉ 3 Common nhỏ (DRG001–003); trứng đầu ngoại lệ 7 giây.
- D06 chi tiết chỉ 3 tuổi sau nở (không suy giảm), size không đổi do tiến hóa. Các ví dụ cũ về nhà chính 17→18 dùng 24h không còn hiệu lực; theo DIR.05.
- D08 EX cần thiết kế điều kiện huyết thống, pity và catalog riêng; không tạo EX mặc định khi chưa đủ nguồn. Rarity tại sở hữu khác trần rarity của loài. Không coi 30 species là 30 mô hình đã sản xuất.
- Tiến hóa thường cấp 42 có thể cần nâng trần bằng các bậc trước. Mọi unlock kiểm tra riêng tuổi, cấp, gene, HQ, vật phẩm; không bắt buộc tech trong core.
- Quest species/skill là nguồn sơ bộ, chưa xác minh unlock và cap 40, khả năng sở hữu hai bố mẹ cùng họ; cần cân chỉnh chi phí và thời điểm để tránh thưởng dồn hoặc mất trứng.
