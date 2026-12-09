using System;

namespace Dravio.Core.Text
{
    /// <summary>
    /// Chuỗi giao diện cho khung UI. Khóa <c>ui.btn.*</c> chép đúng câu từ gói
    /// GameData/localization/ui-copy-and-errors-vi-en-v1.json; các khóa còn lại là bản nháp của client,
    /// chưa có trong gói đã pin, cần LQA và đưa vào gói trước khi dùng thật.
    /// </summary>
    public static class UiStrings
    {
        internal static void Register(Action<string, string, string> add)
        {
            // Nút dùng chung (đã có trong gói ui-copy-and-errors-vi-en-v1).
            add("ui.btn.confirm", "Xác nhận", "Confirm");
            add("ui.btn.cancel", "Hủy", "Cancel");
            add("ui.btn.close", "Đóng", "Close");
            add("ui.btn.claim", "Nhận", "Claim");
            add("ui.btn.collect", "Thu hoạch", "Collect");
            add("ui.btn.feed", "Cho ăn", "Feed");
            add("ui.btn.hatch", "Ấp trứng", "Hatch");
            add("ui.btn.battle", "Chiến đấu", "Battle");
            add("ui.btn.retry", "Thử lại", "Retry");
            add("ui.btn.upgrade", "Nâng cấp", "Upgrade");

            // Lỗi: chép từ error_messages của cùng gói (message_key = error.<CODE>).
            add("error.NOT_OWNED", "Không tìm thấy nội dung thuộc tài khoản.", "This content could not be found in your account.");
            add("error.INSUFFICIENT_FOOD", "Không đủ thức ăn khả dụng.", "Not enough available food.");
            add("error.INVALID_QUANTITY", "Số lượng không hợp lệ.", "Invalid quantity.");
            add("error.FEATURE_LOCKED", "Tính năng chưa mở.", "This feature is not available yet.");
            add("error.INSUFFICIENT", "Không đủ tài nguyên.", "Not enough resources.");
            add("error.HQ_LOCKED", "Cần nâng cấp nhà chính.", "Upgrade your main hall first.");
            add("error.NO_BUILDER", "Không có thợ rảnh.", "No builder is available.");
            add("error.LEVEL_INVALID", "Cấp đích không hợp lệ.", "Invalid target level.");
            add("error.NOT_PRODUCER", "Công trình không sản xuất tài nguyên.", "This building does not produce resources.");
            add("error.CELL_OCCUPIED", "Vị trí không hợp lệ hoặc đã có vật thể.", "This location is invalid or occupied.");
            add("error.NOT_READY", "Chưa đủ điều kiện.", "Requirements have not been met.");
            add("error.ALREADY_CLAIMED", "Đã nhận phần thưởng.", "This reward has already been claimed.");
            add("error.ITEM_MISSING", "Không đủ vật phẩm.", "Not enough items.");
            add("error.PREVIEW_EXPIRED", "Thông tin đã thay đổi, hãy xem lại.", "The information has changed. Please review it again.");
            add("error.TARGET_INVALID", "Không thể sử dụng với mục tiêu này.", "This target is not eligible.");
            add("error.STAGE_LOCKED", "Màn chưa mở.", "This stage is not unlocked.");
            add("error.LINEUP_INVALID", "Đội hình không hợp lệ.", "Invalid lineup.");
            add("error.DRAGON_INELIGIBLE", "Có rồng chưa đủ điều kiện tham chiến.", "One or more dragons are not eligible for battle.");
            add("error.TACTICS_INVALID", "Chiến thuật không hợp lệ.", "Invalid tactics.");
            add("error.VERSION_MISMATCH", "Dữ liệu đã cập nhật; hãy đồng bộ lại.", "Game data has been updated. Please sync again.");
            add("error.OFFLINE", "Mất kết nối. Thử lại khi có mạng.", "Connection lost. Try again when online.");

            // Bản nháp client (chưa có trong gói đã pin).
            add("ui.btn.view", "Xem", "View");
            add("ui.btn.open", "Mở", "Open");
            add("ui.btn.quit", "Thoát", "Quit");
            add("ui.btn.back", "Quay lại", "Back");
            add("ui.btn.more", "Thêm", "More");

            add("ui.hud.level", "Cấp {n}", "Lv {n}");
            add("ui.hud.main.todo", "Việc cần làm", "To-do");
            add("ui.hud.main.dragons", "Rồng", "Dragons");
            add("ui.hud.main.pve", "PvE", "PvE");
            add("ui.hud.main.build", "Xây", "Build");
            add("ui.hud.side.quest", "Nhiệm vụ", "Quests");
            add("ui.hud.side.mail", "Hộp thư", "Mail");
            add("ui.hud.side.bag", "Túi", "Bag");
            add("ui.hud.side.codex", "Codex", "Codex");
            add("ui.hud.side.settings", "Cài đặt", "Settings");
            add("ui.hud.badge.new", "Mới", "New");

            add("ui.builder.idle", "Rảnh", "Idle");
            add("ui.builder.locked", "Mở thợ ở Nhà chính {hq}", "Unlocks at HQ {hq}");
            add("ui.builder.target", "Lên cấp {n}", "To Lv {n}");
            add("ui.builder.done", "Xong", "Done");

            add("res.gold", "Vàng", "Gold");
            add("res.food", "Thức ăn", "Food");
            add("res.wood", "Gỗ", "Wood");
            add("res.stone", "Đá", "Stone");
            add("res.crystal", "Tinh thể", "Crystal");
            add("res.diamond", "Kim cương", "Diamond");
            add("res.leader_xp", "XP thủ lĩnh", "Leader XP");

            add("ui.banner.offline", "Mất kết nối. Đang thử lại…", "Offline. Reconnecting…");
            add("ui.banner.online", "Đã kết nối", "Connected");

            add("ui.todo.title", "Việc cần làm", "To-do");
            add("ui.todo.harvest", "{n} công trình đầy hàng", "{n} buildings ready to collect");
            add("ui.todo.harvest_all", "Thu hoạch tất cả", "Collect all");
            add("ui.todo.feed", "{n} rồng đói", "{n} hungry dragons");
            add("ui.todo.feed_all", "Cho ăn tất cả", "Feed all");
            add("ui.todo.claim.incubate", "Trứng đã nở", "Egg hatched");
            add("ui.todo.builder", "Thợ rảnh · đủ tài nguyên nâng {building}", "Builder free · can upgrade {building}");
            add("ui.todo.hatch", "Ô ấp trống · {n} trứng chờ", "Free nest · {n} eggs waiting");
            add("ui.todo.mail", "{n} thư chưa nhận", "{n} unclaimed mail");
            add("ui.todo.empty", "Đảo đang ổn. Việc tiếp theo lúc {time}.", "All good. Next task at {time}.");

            add("ui.reason.no_food", "Thiếu thức ăn", "Not enough food");
            add("ui.reason.full", "Đã no", "Already full");
            add("ui.reason.offline", "Chờ mạng", "Waiting for network");
            add("ui.reason.busy", "Đang bận", "Busy");
            add("ui.reason.hungry", "Đang đói", "Hungry");

            add("ui.ledger.title", "Tài nguyên", "Resources");

            add("ui.dlist.title", "Đàn rồng · {n}/{cap}", "Dragons · {n}/{cap}");
            add("ui.dlist.full", "Đầy", "Full");
            add("ui.dlist.empty", "Chưa có rồng", "No dragons yet");
            add("ui.dlist.feed_all", "Cho ăn tất cả · {food}", "Feed all · {food}");

            add("ui.badge.sick", "Sức khỏe thấp", "Low health");
            add("ui.badge.hungry", "Đói", "Hungry");
            add("ui.badge.tired", "Kiệt sức", "Exhausted");
            add("ui.badge.done", "Xong việc", "Task done");
            add("ui.badge.evolving", "Tiến hóa", "Evolving");

            add("rarity.Common", "Phổ thông", "Common");
            add("rarity.Uncommon", "Khá", "Uncommon");
            add("rarity.Rare", "Hiếm", "Rare");
            add("rarity.Epic", "Sử thi", "Epic");
            add("rarity.Legendary", "Huyền thoại", "Legendary");
            add("rarity.Mythic", "Thần thoại", "Mythic");

            add("element.fire", "Hỏa", "Fire");
            add("element.wood", "Mộc", "Wood");
            add("element.earth", "Thổ", "Earth");
            add("element.lightning", "Lôi", "Lightning");
            add("element.water", "Thủy", "Water");
            add("element.ice", "Băng", "Ice");
            add("element.wind", "Phong", "Wind");
            add("element.light", "Quang", "Light");
            add("element.dark", "Ám", "Dark");

            add("age.baby", "Rồng non", "Hatchling");
            add("age.juvenile", "Thiếu niên", "Juvenile");
            add("age.adult", "Trưởng thành", "Adult");

            add("ui.dprof.tab.overview", "Tổng quan", "Overview");
            add("ui.dprof.tab.genes", "Gen · Nguyên tố", "Genes · Elements");
            add("ui.dprof.tab.skills", "Kỹ năng", "Skills");
            add("ui.dprof.tab.gear", "Trang bị", "Gear");
            add("ui.dprof.tab.evo", "Tiến hóa", "Evolution");
            add("ui.dprof.mode.advanced", "Chi tiết rồng", "Dragon details");
            add("ui.dprof.mode.simple", "Đơn giản", "Simple");
            add("ui.mail.title", "Hộp thư", "Mail");
            add("ui.mail.tab.reward", "Phần thưởng", "Rewards");
            add("ui.mail.tab.notice", "Thông báo", "Notices");
            add("ui.mail.claim_all", "Nhận tất cả", "Claim all");
            add("ui.mail.expires", "Còn {n} ngày", "{n} days left");
            add("ui.mail.waiting", "Chờ chỗ trống", "Waiting for space");
            add("ui.mail.wait.egg_storage_full", "Kho trứng đầy", "Egg storage is full");
            add("ui.mail.go_nest", "Tới Tổ rồng", "Go to Dragon Nest");
            add("ui.mail.claim_all_done", "Đã nhận {n} thư · {m} thư cần mở", "Claimed {n} mails · {m} need opening");
            add("ui.mail.empty", "Hộp thư trống.", "Your mailbox is empty.");
            add("ui.mail.ago", "{t} trước", "{t} ago");
            add("ui.time.minutes", "{n} phút", "{n} min");
            add("ui.time.hours", "{n} giờ", "{n} h");
            add("ui.time.days", "{n} ngày", "{n} d");

            add("ui.bag.title", "Túi đồ", "Bag");
            add("ui.bag.tab.all", "Tất cả", "All");
            add("ui.bag.tab.skill", "Kỹ năng", "Skills");
            add("ui.bag.tab.evolution", "Tiến hóa", "Evolution");
            add("ui.bag.tab.material", "Nguyên liệu", "Materials");
            add("ui.bag.tab.speedup", "Tăng tốc", "Speedups");
            add("ui.bag.sort", "Sắp xếp: {mode}", "Sort: {mode}");
            add("ui.bag.sort.type", "Loại", "Type");
            add("ui.bag.sort.qty", "Số lượng", "Amount");
            add("ui.bag.sort.new", "Mới", "New");
            add("ui.bag.scroll_group", "Cuộn kỹ năng", "Skill scrolls");
            add("ui.bag.kinds", "{n} loại", "{n} kinds");
            add("ui.bag.back_group", "Tất cả cuộn", "All scrolls");
            add("ui.bag.owned", "Đang có {n}", "You have {n}");
            add("ui.bag.sources", "Nguồn kiếm", "Where to get");
            add("ui.bag.more_sources", "và {n} nguồn khác", "and {n} more");
            add("ui.bag.use", "Sử dụng", "Use");
            add("ui.bag.use_on_dragon", "Dùng cho rồng", "Use on a dragon");
            add("ui.bag.where_used", "Xem nơi dùng", "Where it's used");
            add("ui.bag.reason.no_job", "Không có việc xây đang chạy", "No construction is running");
            add("ui.bag.reason.no_screen", "Chế tạo và trang bị chưa có trong bản này", "Crafting and gear aren't in this build yet");
            add("ui.bag.left", "còn {t}", "{t} left");
            add("ui.bag.preview", "{job} xong sớm {t} · còn {left}", "{job} finishes {t} sooner · {left} left");
            add("ui.bag.waste", "Dư {t} sẽ mất", "{t} extra will be wasted");
            add("ui.bag.just_enough", "Chỉ dùng đủ", "Use just enough");
            add("ui.bag.max", "Tối đa", "Max");
            add("ui.bag.qty", "Số lượng", "Quantity");
            add("ui.bag.target", "Việc", "Job");
            add("ui.toast.item_used", "Đã dùng {n} {item}", "Used {n} {item}");
            add("ui.bag.empty.all", "Túi đang trống. Làm nhiệm vụ để nhận vật phẩm.", "Your bag is empty. Complete quests to earn items.");
            add("ui.bag.empty.skill", "Chưa có sách hay cuộn kỹ năng.", "No skill books or scrolls yet.");
            add("ui.bag.empty.evolution", "Chưa có vật phẩm tiến hóa.", "No evolution items yet.");
            add("ui.bag.empty.material", "Chưa có nguyên liệu.", "No materials yet.");
            add("ui.bag.empty.speedup", "Chưa có tăng tốc.", "No speedups yet.");
            add("ui.bag.empty.go", "Tới Nhiệm vụ", "Go to Quests");
            add("ui.bag.cat.skill_book", "Sách kỹ năng", "Skill book");
            add("ui.bag.cat.skill_scroll", "Cuộn kỹ năng", "Skill scroll");
            add("ui.bag.cat.speedup", "Tăng tốc", "Speedup");
            add("ui.bag.cat.growth_speedup", "Tăng tốc trưởng thành", "Growth speedup");
            add("ui.bag.cat.evolution_fragment", "Vật phẩm tiến hóa", "Evolution item");
            add("ui.bag.cat.evolution_essence", "Vật phẩm tiến hóa", "Evolution item");
            add("ui.bag.cat.evolution_branch_material", "Vật phẩm tiến hóa", "Evolution item");
            add("ui.bag.cat.evolution_reset", "Vật phẩm tiến hóa", "Evolution item");
            add("ui.bag.cat.material", "Nguyên liệu", "Material");
            add("ui.bag.cat.enhance_material", "Nguyên liệu cường hóa", "Enhancement material");
            add("ui.bag.desc.skill_book", "Nâng cấp một kỹ năng rồng đã học.", "Upgrades a skill a dragon has learned.");
            add("ui.bag.desc.skill_scroll", "Dạy rồng một kỹ năng mới.", "Teaches a dragon a new skill.");
            add("ui.bag.desc.speedup", "Rút ngắn {t} một việc xây đang chạy.", "Cuts {t} off a running construction.");
            add("ui.bag.desc.growth_speedup", "Rút ngắn {t} thời gian lớn lên còn lại của một rồng đang lớn.", "Cuts {t} off a growing dragon's remaining growth time.");
            add("ui.bag.desc.evolution_fragment", "Ghép thành tinh hoa tiến hóa.", "Combines into evolution essence.");
            add("ui.bag.desc.evolution_essence", "Thêm lượt tiến hóa cho rồng.", "Adds evolution attempts for a dragon.");
            add("ui.bag.desc.evolution_branch_material", "Mở nhánh tiến hóa riêng của một họ rồng.", "Unlocks a family's own evolution branch.");
            add("ui.bag.desc.evolution_reset", "Đặt lại nhánh tiến hóa đã chọn.", "Resets a chosen evolution branch.");
            add("ui.bag.desc.material", "Dùng để chế tạo và tiến hóa.", "Used for crafting and evolution.");
            add("ui.bag.desc.enhance_material", "Dùng để cường hóa trang bị.", "Used to enhance gear.");
            add("ui.bag.src.pve_first", "Màn PvE {n} · thắng lần đầu", "PvE stage {n} · first win");
            add("ui.bag.src.pve_repeat", "Màn PvE {n} · thắng lại", "PvE stage {n} · repeat win");
            add("ui.bag.src.pve_daily", "Thưởng PvE hằng ngày", "Daily PvE reward");
            add("ui.bag.src.daily", "Nhiệm vụ ngày", "Daily quests");
            add("ui.bag.src.weekly", "Nhiệm vụ tuần", "Weekly quests");
            add("ui.bag.src.main", "Nhiệm vụ chính", "Main quests");
            add("ui.bag.src.family", "Thưởng tuần theo họ rồng", "Weekly family reward");
            add("ui.bag.src.event", "Sự kiện", "Events");
            add("ui.bag.src.achievement", "Thành tựu", "Achievements");
            add("ui.bag.src.recipe", "Chế tạo", "Crafting");
            add("ui.bag.src.evolution", "Mốc tiến hóa", "Evolution milestones");
            add("ui.bag.src.other", "Nguồn khác", "Other sources");

            add("ui.set.title", "Cài đặt", "Settings");
            add("ui.set.tab.audio", "Âm thanh", "Audio");
            add("ui.set.tab.display", "Hiển thị", "Display");
            add("ui.set.tab.access", "Trợ năng", "Accessibility");
            add("ui.set.tab.notify", "Thông báo", "Notifications");
            add("ui.set.tab.lang", "Ngôn ngữ", "Language");
            add("ui.set.tab.account", "Tài khoản", "Account");
            add("ui.set.tab.support", "Hỗ trợ", "Support");
            add("ui.set.tab.legal", "Pháp lý", "Legal");
            add("ui.set.on", "Bật ✓", "On ✓");
            add("ui.set.off", "Tắt", "Off");
            add("ui.set.music", "Nhạc", "Music");
            add("ui.set.sfx", "Hiệu ứng", "Sound effects");
            add("ui.set.voice", "Giọng rồng", "Dragon voices");
            add("ui.set.mute_all", "Tắt hết âm thanh", "Mute all");
            add("ui.set.muted", "Đang tắt hết âm thanh", "All sound is muted");
            add("ui.set.quality", "Chất lượng", "Quality");
            add("ui.set.quality.auto", "Tự đặt theo máy", "Auto");
            add("ui.set.quality.low", "Thấp", "Low");
            add("ui.set.quality.medium", "Trung", "Medium");
            add("ui.set.quality.high", "Cao", "High");
            add("ui.set.quality.warn", "Có thể giật", "May stutter");
            add("ui.set.fps", "Khung hình (FPS)", "Frame rate (FPS)");
            add("ui.set.fps.battery", "Tiết kiệm pin đang giữ 30 FPS", "Battery saver keeps 30 FPS");
            add("ui.set.battery", "Tiết kiệm pin", "Battery saver");
            add("ui.set.battery.desc", "30 FPS, ít hạt hiệu ứng hơn", "30 FPS, fewer particles");
            add("ui.set.text_scale", "Cỡ chữ", "Text size");
            add("ui.set.text_scale.sample", "Rồng của bạn đã no và sẵn sàng làm việc.", "Your dragon is fed and ready to work.");
            add("ui.set.high_contrast", "Tương phản cao", "High contrast");
            add("ui.set.reduce_motion", "Giảm chuyển động", "Reduce motion");
            add("ui.set.colorblind", "Chế độ mù màu", "Colorblind mode");
            add("ui.set.colorblind.desc", "Thêm hoa văn vào chip nguyên tố và thanh", "Adds patterns to element chips and bars");
            add("ui.set.vibration", "Rung", "Vibration");
            add("ui.set.push_master", "Thông báo đẩy", "Push notifications");
            add("ui.set.push.economy", "Kho sản xuất đầy", "Production full");
            add("ui.set.push.hatch", "Ấp xong", "Hatching done");
            add("ui.set.push.evolve", "Tiến hóa xong", "Evolution done");
            add("ui.set.push.quest", "Nhiệm vụ", "Quests");
            add("ui.set.push.research", "Nghiên cứu", "Research");
            add("ui.set.push.event", "Sự kiện", "Events");
            add("ui.set.push.master_off", "Thông báo đẩy đang tắt", "Push notifications are off");
            add("ui.set.push.quiet", "Không gửi 22:00–08:00 · tin kinh tế tối đa 1 lần/ngày", "Nothing sent 22:00–08:00 · economy alerts at most once a day");
            add("ui.set.lang", "Ngôn ngữ", "Language");
            add("ui.set.lang.vi", "Tiếng Việt", "Tiếng Việt");
            add("ui.set.lang.en", "English", "English");
            add("ui.set.account", "Tài khoản", "Account");
            add("ui.set.account.desc", "Liên kết, đăng xuất, xóa tài khoản", "Link, sign out, delete account");
            add("ui.set.player_id", "Mã người chơi", "Player ID");
            add("ui.set.copy", "Sao chép", "Copy");
            add("ui.set.copied", "Đã sao chép mã người chơi", "Player ID copied");
            add("ui.set.report", "Gửi báo lỗi", "Report a bug");
            add("ui.set.report.desc", "Đính kèm nhật ký giúp sửa nhanh hơn", "Attaching logs helps us fix it faster");
            add("ui.set.report.open", "Viết báo lỗi", "Write report");
            add("ui.set.report.hint", "Mô tả lỗi (ít nhất 10 ký tự)", "Describe the bug (at least 10 characters)");
            add("ui.set.report.attach", "Đính kèm nhật ký", "Attach logs");
            add("ui.set.report.send", "Gửi", "Send");
            add("ui.set.report.short", "Mô tả cần ít nhất 10 ký tự", "Please write at least 10 characters");
            add("ui.set.report.sent", "Đã gửi báo lỗi · mã phiếu {id}", "Report sent · ticket {id}");
            add("ui.set.faq", "Câu hỏi thường gặp", "FAQ");
            add("ui.set.community", "Cộng đồng", "Community");
            add("ui.set.tos", "Điều khoản dịch vụ", "Terms of Service");
            add("ui.set.privacy", "Chính sách riêng tư", "Privacy Policy");
            add("ui.set.licenses", "Giấy phép mã nguồn mở", "Open-source licenses");
            add("ui.set.no_content", "Chưa có nội dung trong bản này", "Not available in this build yet");
            add("ui.set.footer", "Phiên bản {app} · dữ liệu {data}", "Version {app} · data {data}");
            add("ui.set.update", "Có bản mới", "Update available");

            add("ui.pve.title", "PvE", "PvE");
            add("ui.pve.suggest", "Gợi ý: cấp {lv} · {n} rồng · {roles}", "Suggested: Lv {lv} · {n} dragons · {roles}");
            add("ui.pve.not_required", "gợi ý, không bắt buộc", "a suggestion, not a requirement");
            add("ui.pve.role.any", "vai trò bất kỳ", "any role");
            add("ui.pve.role.attack", "tấn công", "attack");
            add("ui.pve.role.defense", "phòng thủ", "defense");
            add("ui.pve.role.support", "hỗ trợ", "support");
            add("ui.pve.role.attack_or_support", "tấn công hoặc hỗ trợ", "attack or support");
            add("ui.pve.role.support_or_defense", "hỗ trợ hoặc phòng thủ", "support or defense");
            add("ui.pve.win", "Hạ hết kẻ địch trong {t}", "Defeat all enemies within {t}");
            add("ui.pve.first_win", "Thưởng lần đầu", "First-win reward");
            add("ui.pve.first_claimed", "Đã nhận ✓", "Claimed ✓");
            add("ui.pve.repeat", "Thưởng lặp", "Repeat reward");
            add("ui.pve.repeat_left", "Thưởng lặp còn {n}/3 hôm nay (chung mọi màn)", "{n}/3 repeat rewards left today (shared by all stages)");
            add("ui.pve.no_loss", "Thua không mất rồng hay tài nguyên", "Losing costs no dragons or resources");
            add("ui.pve.boss", "Trùm · {n} giai đoạn", "Boss · {n} phases");
            add("ui.pve.locked_hq", "Cần Nhà chính {n}", "Requires Main Hall {n}");
            add("ui.pve.locked_prev", "Thắng màn {m} trước", "Win stage {m} first");
            add("ui.pve.locked_hq_short", "NC {n}", "HQ {n}");
            add("ui.pve.prepare", "Chuẩn bị", "Prepare");
            add("ui.pve.quick", "Đánh nhanh với đội cũ", "Quick fight with last team");
            add("ui.pve.quick_missing", "Đội cũ thiếu {n} rồng", "Last team is missing {n} dragons");
            add("ui.prep.front", "Trước", "Front");
            add("ui.prep.back", "Sau", "Back");
            add("ui.prep.empty_slot", "+ {n}", "+ {n}");
            add("ui.prep.enemies", "Kẻ địch", "Enemies");
            add("ui.prep.tactics", "Mục tiêu: {t}", "Target: {t}");
            add("ui.prep.tactic.nearest", "Gần nhất", "Nearest");
            add("ui.prep.tactic.lowest_hp", "Máu thấp nhất", "Lowest HP");
            add("ui.prep.tactic.strongest", "Mạnh nhất", "Strongest");
            add("ui.prep.tactic.protect_ally", "Bảo vệ đồng đội", "Protect allies");
            add("ui.prep.tactic.nearest.desc", "Đánh kẻ địch gần nhất", "Attack the closest enemy");
            add("ui.prep.tactic.lowest_hp.desc", "Kết liễu kẻ yếu", "Finish off the weakest");
            add("ui.prep.tactic.strongest.desc", "Nhắm kẻ có tấn công cao nhất", "Target the hardest hitter");
            add("ui.prep.tactic.protect_ally.desc", "Đánh kẻ đang nhắm đồng đội yếu nhất", "Hit whoever targets your weakest ally");
            add("ui.prep.auto_fill", "Điền đội lần trước", "Fill last team");
            add("ui.prep.fight", "Đánh", "Fight");
            add("ui.prep.need_one", "Chọn ít nhất 1 rồng", "Pick at least 1 dragon");
            add("ui.prep.fewer", "Ít hơn số rồng gợi ý ({n})", "Fewer than suggested ({n})");
            add("ui.prep.match.up", "Mạnh hơn ▲", "Stronger ▲");
            add("ui.prep.match.down", "Yếu hơn ▼", "Weaker ▼");
            add("ui.prep.match.even", "Ngang", "Even");
            add("ui.prep.reason.evolving", "Đang tiến hóa", "Evolving");
            add("ui.prep.reason.busy", "Đang làm việc", "Working");
            add("ui.prep.reason.age", "Chưa đủ tuổi (cần Thiếu niên)", "Too young (needs Juvenile)");
            add("ui.prep.reason.health", "Sức khỏe dưới 40", "Health below 40");
            add("ui.prep.reason.in_team", "Đã trong đội", "Already in team");
            add("ui.result.win", "Thắng", "Victory");
            add("ui.result.lose", "Thua", "Defeat");
            add("ui.result.time", "Thời gian {t}", "Time {t}");
            add("ui.result.egg", "Trứng {species} · đã vào kho trứng", "{species} egg · added to egg storage");
            add("ui.result.no_repeat", "Hết thưởng lặp hôm nay", "No repeat rewards left today");
            add("ui.result.left", "Thưởng lặp còn {n}/3", "{n}/3 repeat rewards left");
            add("ui.result.no_reward", "Không có thưởng khi thua", "No rewards on defeat");
            add("ui.result.tip_element", "Kẻ địch hệ {a} mạnh hơn rồng hệ {b}", "{a} enemies are strong against {b} dragons");
            add("ui.result.tip_level", "Cấp gợi ý {n}, đội trung bình {m}", "Suggested level {n}, your team averages {m}");
            add("ui.result.next", "Màn kế tiếp", "Next stage");
            add("ui.result.retry", "Đánh lại", "Fight again");
            add("ui.result.change", "Đổi đội", "Change team");
            add("ui.result.home", "Về đảo", "Back to island");

            add("ui.quest.title", "Nhiệm vụ", "Quests");
            add("ui.quest.tab.main", "Chính", "Main");
            add("ui.quest.tab.daily", "Ngày", "Daily");
            add("ui.quest.tab.weekly", "Tuần", "Weekly");
            add("ui.quest.reset_in", "Làm mới sau {t}", "Refreshes in {t}");
            add("ui.quest.claim_all", "Nhận tất cả ({n})", "Claim all ({n})");
            add("ui.quest.claim", "Nhận", "Claim");
            add("ui.quest.go", "Đi tới", "Go");
            add("ui.quest.claimed", "Đã nhận", "Claimed");
            add("ui.quest.locked_tutorial", "Mở sau hướng dẫn", "Unlocks after the tutorial");
            add("ui.quest.locked_prev", "Mở sau nhiệm vụ trước", "Unlocks after the previous quest");
            add("ui.quest.empty", "Chưa có nhiệm vụ ở đây.", "No quests here yet.");
            add("ui.quest.egg", "Trứng {species}", "{species} egg");
            add("ui.quest.points.daily", "Đã nhận {a}/{b} việc hôm nay", "{a}/{b} tasks claimed today");
            add("ui.quest.points.weekly", "Ngày hoàn thành {a}/{b}", "Days completed {a}/{b}");
            add("ui.quest.chest", "Rương ngày", "Daily chest");
            add("ui.quest.chest.need", "Nhận thêm {n} việc để mở", "Claim {n} more tasks to open");
            add("ui.quest.chest.claimed", "Đã nhận rương hôm nay", "Today's chest is claimed");
            add("ui.quest.trig.collect_any", "Thu hoạch {n} lần", "Collect {n} times");
            add("ui.quest.trig.feed_food", "Cho rồng ăn {n} thức ăn", "Feed dragons {n} food");
            add("ui.quest.trig.build_steps_or_pve_win", "Xong {n} bậc xây hoặc thắng PvE", "Finish {n} build steps or PvE wins");
            add("ui.quest.trig.collect_food", "Thu {n} thức ăn", "Collect {n} food");
            add("ui.quest.trig.visit_dragon_profile", "Xem hồ sơ một con rồng", "View a dragon's profile");
            add("ui.quest.trig.daily_complete", "Hoàn thành nhiệm vụ ngày {n} lần", "Complete the daily set {n} times");
            add("ui.quest.trig.daily_claimed", "Nhận {n} việc ngày", "Claim {n} daily tasks");
            add("ui.toast.quest_claimed", "Đã nhận: {rewards}", "Received: {rewards}");
            add("ui.toast.quest_claimed_n", "Đã nhận {n} nhiệm vụ", "Claimed {n} quests");
            add("ui.toast.quest_claimed_some", "Đã nhận {n} nhiệm vụ · {m} lỗi", "Claimed {n} quests · {m} failed");

            add("ui.dprof.group.care", "Chăm sóc", "Care");
            add("ui.dprof.group.combat", "Chỉ số chiến đấu", "Combat stats");
            add("ui.dprof.level_max", "Tối đa", "Max");
            add("ui.dprof.tab_skeleton", "Nội dung tab này dựng ở bước sau.", "This tab is built in a later step.");

            add("ui.bio.satiety", "No", "Fullness");
            add("ui.bio.energy", "Năng lượng", "Energy");
            add("ui.bio.health", "Sức khỏe", "Health");
            add("ui.bio.normal", "Bình thường", "Normal");
            add("ui.bio.hungry", "Đói — hiệu quả {p}", "Hungry — {p} efficiency");
            add("ui.bio.starving", "Rất đói — ngừng làm việc", "Starving — stops working");
            add("ui.bio.tired", "Mệt — đang nghỉ", "Tired — resting");
            add("ui.bio.sick", "Sức khỏe thấp — không ra trận", "Low health — can't battle");

            add("ui.stat.hp", "HP", "HP");
            add("ui.stat.atk", "Tấn công", "Attack");
            add("ui.stat.def", "Phòng thủ", "Defense");
            add("ui.stat.spd", "Tốc độ", "Speed");
            add("ui.stat.crit", "Chí mạng", "Crit");
            add("ui.stat.res", "Kháng", "Resist");

            add("ui.task.resting", "Đang nghỉ", "Resting");
            add("ui.task.build", "Hỗ trợ xây {building} · còn {t}", "Helping build {building} · {t} left");
            add("ui.task.production", "Làm ở {building} · còn {t}", "Working at {building} · {t} left");

            add("ui.exit.title", "Thoát Dravio?", "Quit Dravio?");
            add("ui.exit.body", "Tiến trình đã lưu trên máy chủ.", "Your progress is saved on the server.");

            add("ui.toast.not_built", "Màn {screen} chưa có trong bản khung UI", "{screen} isn't in this UI skeleton yet");
            add("ui.toast.fed", "{name} đã no", "{name} is full");
            add("ui.toast.fed_all", "Đã cho {n} rồng ăn", "Fed {n} dragons");
            add("ui.toast.collected", "Đã thu hoạch", "Collected");
            add("ui.toast.collected_n", "+{n} {res}", "+{n} {res}");
            add("ui.toast.upgrade_started", "Bắt đầu nâng {building} lên cấp {n}", "Upgrading {building} to Lv {n}");
            add("ui.toast.upgrade_done", "{building} đã lên cấp {n}", "{building} reached Lv {n}");

            add("ui.bld.title", "{name} · Cấp {n}", "{name} · Lv {n}");
            add("ui.bld.tab.info", "Thông tin", "Info");
            add("ui.bld.tab.upgrade", "Nâng cấp", "Upgrade");
            add("ui.bld.collect", "Thu hoạch {n}", "Collect {n}");
            add("ui.bld.progress", "Xem tiến độ", "View progress");
            add("ui.bld.upgrade_step", "Nâng bậc {k}", "Upgrade step {k}");
            add("ui.bld.buffer", "{have} / {cap} · Đầy lúc {time}", "{have} / {cap} · Full at {time}");
            add("ui.bld.buffer_full", "{have} / {cap} · Đã đầy", "{have} / {cap} · Full");
            add("ui.bld.rate", "Sản lượng", "Output");
            add("ui.bld.rate_value", "{n}/giờ", "{n}/h");
            add("ui.bld.capacity", "Sức chứa", "Capacity");
            add("ui.bld.protection", "Bảo vệ mỗi loại", "Protected each");
            add("ui.bld.hq_unlocks", "Nâng Nhà chính để mở công trình, cấp và thợ mới", "Upgrade the Main Hall to unlock buildings, levels and builders");
            add("ui.bld.max", "Tối đa", "Max");
            add("ui.bld.time", "Thời gian {t}", "Time {t}");
            add("ui.bld.steps", "Bậc {k}/{n}", "Step {k}/{n}");
            add("ui.bld.req_hq", "Nhà chính {n}", "Main Hall {n}");
            add("ui.bld.job", "Đang nâng lên cấp {n} · còn {t}", "Upgrading to Lv {n} · {t} left");
            add("ui.bld.job_done", "Xong, chờ máy chủ chốt", "Done, waiting for server");
            add("ui.bld.effect", "{label}: {now} → {next}", "{label}: {now} → {next}");
            add("ui.bld.effect_max", "{label}: {now} (tối đa)", "{label}: {now} (max)");

            add("ui.catalog.title", "Xây", "Build");
            add("ui.catalog.builders", "Thợ rảnh {free}/{total}", "Free builders {free}/{total}");
            add("ui.catalog.tab.production", "Sản xuất", "Production");
            add("ui.catalog.tab.dragon", "Rồng", "Dragons");
            add("ui.catalog.tab.storage", "Kho", "Storage");
            add("ui.catalog.tab.decor", "Trang trí", "Decor");
            add("ui.catalog.tab.road", "Đường", "Roads");
            add("ui.catalog.built", "Đã xây {a}/{b}", "Built {a}/{b}");
            add("ui.catalog.full", "Đã đủ", "Limit reached");
            add("ui.catalog.locked", "Nhà chính {n}", "Main Hall {n}");
            add("ui.catalog.have", "Đã có", "Owned");
            add("ui.catalog.free", "Miễn phí", "Free");

            add("ui.place.drag_hint", "Kéo để di chuyển", "Drag to move");
            add("ui.place.valid", "Hợp lệ", "Valid");
            add("ui.place.overlap_building", "Chồng lên {name}", "Overlaps {name}");
            add("ui.place.outside", "Ngoài đảo", "Outside the island");
            add("ui.place.confirm", "Đặt", "Place");
            add("ui.place.rotate", "Xoay", "Rotate");
            add("ui.toast.build_started", "Bắt đầu xây {building}", "Started building {building}");

            add("ui.dpanel.profile", "Hồ sơ", "Profile");
            add("ui.dpanel.assign", "Giao việc", "Assign");
            add("ui.reason.no_assign_action", "Chưa có lệnh giao việc trong bản này", "Assigning isn't available in this build");

            add("ui.reason.max_level", "Đã đạt cấp tối đa", "Max level reached");
            add("ui.reason.upgrading", "Đang nâng cấp", "Upgrading");
            add("ui.reason.hq", "Cần Nhà chính {n}", "Needs Main Hall {n}");

            add("ui.dev.night", "Đêm", "Night");
            add("ui.dev.lang", "EN", "VI");
            add("ui.dev.text_scale", "Chữ {p}", "Text {p}");
            add("ui.dev.offline", "Mất mạng", "Offline");
            add("ui.dev.overflow", "Kiểm tràn chữ", "Check overflow");
            add("ui.dev.overflow_ok", "Không có chữ tràn (vi + en)", "No text overflow (vi + en)");
            add("ui.dev.overflow_found", "{n} nhãn tràn, xem Console", "{n} labels overflow, see Console");
        }
    }
}
