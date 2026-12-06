# 60 kỹ năng — thông số từng cấp

Không có nguyên tố bắt buộc. Chỉ số thử nghiệm; giữ 8 ví dụ GDD. Cần engine và kiểm thử ngân sách.

| ID | Tên | Loại/hiệu ứng | Lv1–5 | Hồi chiêu giây | Mục tiêu / số tối đa | Tầm / bán kính / góc | Điều kiện | Mô tả |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SKL_001 | Hơi thở rực | active/attack | 1.5/1.65/1.8/1.95/2.15 | 12/11.5/11/10.5/10 | cone_3_tiles / 3 | 3/0/90 | target_in_range | Gây sát thương hình nón 3 ô, tối đa 3 mục tiêu. |
| SKL_002 | Vảy cứng | passive/defense_pct | 6/7/8/9/10 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Tăng DEF bản thân trong trận. |
| SKL_003 | Tiếng gầm | active/slow_duration | 2/2.25/2.5/2.75/3 | 15/15/15/15/15 | radius_2_tiles / 3 | 0/2/0 | target_in_range | Giảm tốc 30% trong vùng 2 ô. |
| SKL_004 | Nhựa sống | active/heal_max_hp_pct | 12/13.5/15/16.5/18 | 20/19/18/17/16 | lowest_hp_ally / 1 | 5/0/0 | target_hp_fraction<=0.8 | Hồi HP cho đồng đội có tỷ lệ HP thấp nhất. |
| SKL_005 | Phản đòn | trigger/reflect_damage_pct | 20/22/24/27/30 | 5/5/5/5/5 | attacker / 1 | 0/0/0 | on_direct_damage_received | 15% cơ hội phản sát thương, hồi nội bộ 5 giây; không phản dây chuyền. |
| SKL_006 | Cần mẫn | passive/production_bonus_pct | 5/6/7/8/10 | 0/0/0/0/0 | self / 1 | 0/0/0 | assigned_production | Tăng hỗ trợ sản xuất khi được gán công trình. |
| SKL_007 | Tay thợ | passive/build_bonus_pct | 5/6/7/8/10 | 0/0/0/0/0 | self / 1 | 0/0/0 | assigned_build | Tăng hỗ trợ xây khi được gán dự án. |
| SKL_008 | Lưng rộng | passive/cargo_bonus_pct | 6/7/8/9/10 | 0/0/0/0/0 | self / 1 | 0/0/0 | assigned_cargo | Tăng sức tải đoàn khi được gán vận chuyển. |
| SKL_009 | Cắn chính xác | active/attack | 1.6/1.76/1.92/2.08/2.24 | 12/12/12/12/12 | lowest_hp_enemy / 1 | 1.4/0/0 | target_hp_fraction<=0.45 | Kết liễu mục tiêu yếu; nếu không có mục tiêu dưới 45% HP thì đánh thường. |
| SKL_010 | Vồ nhanh | active/attack | 1.2/1.32/1.44/1.56/1.68 | 9/9/9/9/9 | nearest_enemy / 1 | 2.4/0/0 | target_in_range | Đòn ngắn hồi nhanh, ưu tiên kẻ gần nhất. |
| SKL_011 | Quật đuôi | active/attack | 1.8/1.98/2.16/2.34/2.52 | 13.5/13.5/13.5/13.5/13.5 | highest_atk_enemy_in_range / 1 | 2.2/0/0 | target_in_range | Đánh kẻ có ATK cao nhất trong tầm. |
| SKL_012 | Móng xé | active/attack | 1.6/1.76/1.92/2.08/2.24 | 12/12/12/12/12 | lowest_def_enemy_in_range / 1 | 1.5/0/0 | target_in_range | Ưu tiên đối thủ có DEF thấp nhất. |
| SKL_013 | Đâm sừng | active/attack | 2/2.2/2.4/2.6/2.8 | 15/15/15/15/15 | highest_def_enemy_in_range / 1 | 1.6/0/0 | target_in_range | Tấn công mục tiêu phòng thủ cao; không xuyên giáp bổ sung. |
| SKL_014 | Lao tới | active/attack | 1.8/1.98/2.16/2.34/2.52 | 13.5/13.5/13.5/13.5/13.5 | furthest_enemy_in_range / 1 | 3.5/0/0 | target_in_range | Đánh kẻ xa nhất trong tầm; không dịch chuyển tức thời. |
| SKL_015 | Nanh xoáy | active/attack | 1.6/1.76/1.92/2.08/2.24 | 12/12/12/12/12 | highest_hp_fraction_enemy / 1 | 2/0/0 | target_in_range | Chọn kẻ địch còn tỷ lệ HP cao nhất. |
| SKL_016 | Cú bổ | active/attack | 2/2.2/2.4/2.6/2.8 | 15/15/15/15/15 | highest_max_hp_enemy / 1 | 2.8/0/0 | target_in_range | Tập trung mục tiêu có HP tối đa lớn nhất. |
| SKL_017 | Sóng xung kích | active/attack | 1/1.1/1.2/1.3/1.4 | 8/8/8/8/8 | enemy_circle_self / 3 | 0/2/0 | enemy_count_in_area>=2 | Sóng tròn quanh bản thân, tối đa 3 kẻ địch. |
| SKL_018 | Đập đất | active/attack | 1.13/1.24/1.35/1.46/1.57 | 12/12/12/12/12 | enemy_circle_self / 4 | 0/1.5/0 | enemy_count_in_area>=2 | Tầm nhỏ, tối đa 4 kẻ địch đứng sát. |
| SKL_019 | Quét cánh | active/attack | 1.5/1.65/1.8/1.95/2.1 | 12/12/12/12/12 | enemy_cone / 3 | 3/0/120 | enemy_count_in_area>=2 | Quét hình quạt rộng, không yêu cầu rồng có cánh. |
| SKL_020 | Vòng xoáy | active/attack | 1.5/1.65/1.8/1.95/2.1 | 12/12/12/12/12 | enemy_circle_target / 3 | 4/1.25/0 | enemy_count_in_area>=2 | Vùng tròn tại mục tiêu ở xa. |
| SKL_021 | Hất đuôi | active/attack | 1.5/1.65/1.8/1.95/2.1 | 8/8/8/8/8 | enemy_cone / 2 | 2.5/0/180 | enemy_count_in_area>=2 | Quét nửa vòng trước mặt, tối đa hai mục tiêu. |
| SKL_022 | Vũ điệu móng | active/attack | 0.9/0.99/1.08/1.17/1.26 | 12/12/12/12/12 | enemy_circle_self / 5 | 0/1.6/0 | enemy_count_in_area>=3 | Đòn nhiều mục tiêu, hệ số mỗi mục tiêu thấp. |
| SKL_023 | Che chắn | active/shield_max_hp_pct | 16/17.6/19.2/20.8/22.4 | 20/20/20/20/20 | lowest_hp_ally / 1 | 5/0/0 | target_hp_fraction<=0.60 | Khiên khẩn cấp cho đồng đội yếu. |
| SKL_024 | Giáp đồng đội | active/shield_max_hp_pct | 8/8.8/9.6/10.4/11.2 | 30/30/30/30/30 | allies_circle_self / 3 | 0/3/0 | ally_count_in_area>=2 | Khiên nhỏ cho tối đa 3 đồng đội gần. |
| SKL_025 | Chắn đường | active/shield_max_hp_pct | 16/17.6/19.2/20.8/22.4 | 20/20/20/20/20 | self / 1 | 0/0/0 | self_hp_fraction<=0.65 | Khiên bản thân khi đang chịu áp lực. |
| SKL_026 | Bảo hộ | active/shield_max_hp_pct | 16/17.6/19.2/20.8/22.4 | 20/20/20/20/20 | highest_atk_ally / 1 | 5/0/0 | target_hp_fraction<=0.8 | Bảo vệ rồng sát thương cao nhất. |
| SKL_027 | Phòng tuyến | active/shield_max_hp_pct | 10/11/12/13/14 | 25/25/25/25/25 | frontline_ally_pair / 2 | 5/0/0 | eligible_ally_count>=2 | Chia khiên cho hai đồng đội ở tuyến đầu. |
| SKL_028 | Vệ sĩ | active/shield_max_hp_pct | 12/13.2/14.4/15.6/16.8 | 15/15/15/15/15 | nearest_other_ally / 1 | 3/0/0 | target_hp_fraction<=0.7 | Khiên hồi nhanh cho đồng đội gần nhất, không tự chọn. |
| SKL_029 | Chữa lành | active/heal_max_hp_pct | 12/13.2/14.4/15.6/16.8 | 20/20/20/20/20 | lowest_hp_ally / 1 | 5/0/0 | target_hp_fraction<=0.50 | Hồi phục cứu nguy; không hồi sinh. |
| SKL_030 | Hơi thở dịu | active/heal_max_hp_pct | 6/6.6/7.2/7.8/8.4 | 30/30/30/30/30 | allies_circle_self / 3 | 0/3/0 | injured_ally_count>=2 | Hồi lượng nhỏ cho nhóm đồng đội gần. |
| SKL_031 | Hồi sức | active/heal_max_hp_pct | 12/13.2/14.4/15.6/16.8 | 20/20/20/20/20 | self / 1 | 0/0/0 | self_hp_fraction<=0.55 | Tự hồi khi máu thấp. |
| SKL_032 | Chia sẻ sinh lực | active/heal_max_hp_pct | 9/9.9/10.8/11.7/12.6 | 15/15/15/15/15 | lowest_hp_other_ally / 1 | 4/0/0 | target_hp_fraction<=0.65 | Hồi nhanh một đồng đội, không tự hồi. |
| SKL_033 | Bàn tay lành | active/heal_max_hp_pct | 15/16.5/18/19.5/21 | 25/25/25/25/25 | highest_missing_hp_ally / 1 | 5/0/0 | target_hp_fraction<=0.70 | Ưu tiên lượng HP đã mất tuyệt đối cao nhất. |
| SKL_034 | Tịnh dưỡng | active/heal_max_hp_pct | 7.5/8.25/9/9.75/10.5 | 25/25/25/25/25 | frontline_ally_pair / 2 | 5/0/0 | injured_ally_count>=2 | Chia hồi phục cho hai đồng đội tuyến đầu. |
| SKL_035 | Bước vững | passive/defense_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | while_hp_above_50 | Tăng DEF khi còn trên 50% HP; tắt dưới ngưỡng. |
| SKL_036 | Bản năng né | passive/dodge_pct | 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Thêm xác suất né đòn trực tiếp; không né DoT. |
| SKL_037 | Tập trung | passive/accuracy_pct | 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Giảm xác suất đánh trượt; không vượt 100% trúng. |
| SKL_038 | Móng sắc | passive/attack_pct | 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Tăng ATK trong trận, không tăng sản lượng. |
| SKL_039 | Nhịp nhanh | passive/attack_speed_pct | 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Giảm chu kỳ đòn thường; không giảm hồi chiêu kỹ năng. |
| SKL_040 | Kiên cường | passive/hp_pct | 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | Tăng HP tối đa tại lúc snapshot trận. |
| SKL_041 | Hộ thân | passive/defense_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | while_hp_at_or_below_50 | Tăng DEF khi HP còn 50% trở xuống. |
| SKL_042 | Bền bỉ | passive/hp_pct | 4/4.4/4.8/5.2/5.6 | 0/0/0/0/0 | self / 1 | 0/0/0 | always | HP tối đa +4%; bổ trợ hồi HP ngoài trận +10%, không hồi sinh. |
| SKL_043 | Nhặt nhanh | passive/gather_speed_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | gather_node_type_food | Chỉ tăng tốc thu thập thức ăn trên bản đồ. |
| SKL_044 | Khai thác tinh | passive/gather_speed_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | gather_node_type_crystal | Chỉ tăng tốc khai thác tinh thể. |
| SKL_045 | Vận tải giỏi | passive/cargo_bonus_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | cargo_kind_wood | Tăng sức tải gỗ. |
| SKL_046 | Thu gom | passive/gather_speed_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | gather_node_type_stone | Chỉ tăng tốc khai thác đá. |
| SKL_047 | Thợ khéo | passive/build_bonus_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | building_upgrade_only | Tăng hỗ trợ nâng cấp công trình, không tác dụng khi xây mới. |
| SKL_048 | Chuyên chở | passive/cargo_bonus_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | cargo_kind_stone | Tăng sức tải đá. |
| SKL_049 | Tinh mắt | passive/gather_speed_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | gather_node_type_gold | Chỉ tăng tốc khai thác vàng. |
| SKL_050 | Đi đường tắt | passive/travel_speed_pct | 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0 | self / 1 | 0/0/0 | return_trip_only | Tăng tốc hành trình trở về, không tăng sức tải. |
| SKL_051 | Gầm cảnh cáo | active/slow_duration | 1.5/1.65/1.8/1.95/2.1 | 15/15/15/15/15 | enemy_cone / 2 | 3/0/90 | enemy_count_in_area>=2 | Làm chậm hai kẻ trước mặt. |
| SKL_052 | Đẩy lui | active/slow_duration | 2/2.2/2.4/2.6/2.8 | 10/10/10/10/10 | nearest_enemy / 1 | 1.5/0/0 | target_in_range | Cản kẻ sát bên; chỉ giảm tốc, không đẩy vị trí. |
| SKL_053 | Cản bước | active/slow_duration | 2.4/2.64/2.88/3/3 | 12/12/12/12/12 | fastest_enemy_in_range / 1 | 3/0/0 | target_in_range | Ưu tiên kẻ di chuyển nhanh nhất. |
| SKL_054 | Gây nhiễu | active/slow_duration | 3/3/3/3/3 | 15/15/15/15/15 | highest_atk_enemy_in_range / 1 | 4/0/0 | target_in_range | Giảm tốc di chuyển đối thủ tấn công mạnh nhất. |
| SKL_055 | Dồn ép | active/slow_duration | 1.6/1.76/1.92/2.08/2.24 | 24/24/24/24/24 | enemy_circle_target / 3 | 4/1.25/0 | enemy_count_in_area>=2 | Làm chậm vùng tại mục tiêu, không gây stun. |
| SKL_056 | Mất nhịp | active/slow_duration | 1.6/1.76/1.92/2.08/2.24 | 8/8/8/8/8 | furthest_enemy_in_range / 1 | 3.5/0/0 | target_in_range | Giảm tốc ngắn, hồi nhanh, ưu tiên kẻ xa. |
| SKL_057 | Hỗ trợ tiến công | active/atk_buff_pct | 10/11/12/13/14 | 18/18/18/18/18 | highest_atk_ally / 1 | 5/0/0 | target_alive | Tăng ATK cho đồng đội gây sát thương chính. |
| SKL_058 | Thủ thế tập thể | active/def_buff_pct | 6/6.6/7.2/7.8/8.4 | 30/30/30/30/30 | allies_circle_self / 3 | 0/3/0 | ally_count_in_area>=2 | Tăng DEF nhóm gần. |
| SKL_059 | Khích lệ | active/atk_buff_pct | 7/7.7/8.4/9.1/9.8 | 25/25/25/25/25 | frontline_ally_pair / 2 | 5/0/0 | eligible_ally_count>=2 | Tăng ATK hai đồng đội tuyến đầu. |
| SKL_060 | Hợp lực | active/def_buff_pct | 12/13.2/14.4/15.6/16.8 | 22/22/22/22/22 | lowest_hp_ally / 1 | 5/0/0 | target_hp_fraction<=0.6 | Tăng DEF khi đồng đội bị đe dọa. |
