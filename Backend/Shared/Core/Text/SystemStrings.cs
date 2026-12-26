using System;

namespace WingsToLight.Core.Text
{
    /// <summary>
    /// Chữ của màn hệ thống P0: khởi động, điều khoản lần đầu, trang pháp lý, yêu cầu xóa tài khoản, popup mạng và mã lỗi
    /// trong error_catalog mà bảng chính chưa có. Câu <c>error.*</c> chép nguyên từ catalog; <c>ui.legal.*</c> là bản tóm tắt
    /// cho đợt thử kín, chờ chủ dự án duyệt.
    /// </summary>
    internal static class SystemStrings
    {
        internal static void Register(Action<string, string, string> add)
        {
            // Khởi động
            add("ui.boot.stage.connect", "Đang kết nối…", "Connecting…");
            add("ui.boot.stage.data", "Đang tải đảo của bạn…", "Loading your island…");
            add("ui.boot.stage.island", "Đang dựng đảo…", "Preparing your island…");
            add("ui.boot.version_only", "Bản {v}", "v{v}");
            add("ui.launch.error_title", "Chưa vào được đảo", "Couldn't open your island");
            add("ui.launch.closed_title", "Bản thử chưa mở", "Test not open yet");
            add("ui.launch.closed_body", "Bản cài này chưa được mở kết nối. Hãy dùng đường dẫn thử nghiệm mới nhất mà bạn nhận được.", "This build isn't connected yet. Use the latest test link you received.");
            add("ui.launch.invite_invalid", "Mã mời gồm 64 ký tự, chỉ có số và chữ thường a–f. Hãy dán lại nguyên mã.", "An invite code has 64 characters: digits and lowercase a–f only. Paste the whole code again.");
            add("ui.launch.invite_placeholder", "Dán mã mời vào đây", "Paste your invite code here");

            // Popup mạng và lỗi
            add("ui.sys.reconnecting_title", "Đang nối lại", "Reconnecting");
            add("ui.sys.reconnecting_body", "Mạng đang chập chờn. Wings to Light đang tự nối lại, việc trên đảo vẫn chạy tiếp.", "Your connection is unstable. Wings to Light is reconnecting; work on your island keeps going.");
            add("ui.error.generic", "Chưa thực hiện được. Hãy thử lại sau ít phút.", "That didn't work. Please try again in a few minutes.");
            add("ui.error.server", "Máy chủ đang gặp sự cố. Hãy thử lại sau ít phút.", "The server is having a problem. Please try again in a few minutes.");
            add("ui.error.maintenance", "Máy chủ đang bảo trì. Hãy quay lại sau.", "The server is under maintenance. Please come back later.");
            add("error.REQ_MISSING", "Chưa đạt điều kiện.", "A requirement has not been met.");
            add("error.NO_EVOLUTION_ATTEMPT", "Không còn lượt tiến hóa.", "No evolution attempts remain.");
            add("error.JOB_FINISHED", "Công việc đã hoàn tất.", "This task has already finished.");
            add("error.SLOT_BUSY", "Ô đang hoạt động.", "This slot is in use.");
            add("error.QUEUE_FULL", "Hàng chờ đã đầy.", "The queue is full.");
            add("error.PREREQ_MISSING", "Thiếu công nghệ tiên quyết.", "A prerequisite technology is missing.");
            add("error.SESSION_REPLACED", "Tài khoản đang được sử dụng ở thiết bị khác.", "Your account is being used on another device.");
            add("error.SOCKET_CAP", "Không đủ ô khảm hợp lệ.", "Not enough eligible gem sockets.");
            add("error.SOCKET_OCCUPIED", "Ô khảm đã có ngọc.", "This socket already contains a gem.");
            add("error.SOCKET_EMPTY", "Ô khảm chưa có ngọc.", "This socket is empty.");
            add("error.GEAR_RECIPE_INVALID", "Ba trang bị hoặc đầu ra nâng độ hiếm không hợp lệ.", "The three gear items or rarity upgrade output are invalid.");
            add("error.ROUTE_BLOCKED", "Tuyến đường không hợp lệ.", "This route is not available.");
            add("error.NODE_OCCUPIED", "Điểm tài nguyên đang có đoàn khác.", "Another expedition is at this resource point.");
            add("error.SHIELD_ACTIVE", "Đảo đang được bảo vệ.", "This island is protected.");
            add("error.RAID_CAP", "Đã đạt giới hạn đột kích.", "The raid limit has been reached.");
            add("error.MARKET_BLOCKED", "Lô hàng không còn đủ số lượng.", "The listing no longer has enough stock.");
            add("error.PRICE_CHANGED", "Giá hoặc số lượng thay đổi.", "The price or quantity has changed.");
            add("error.ROLE_FORBIDDEN", "Vai trò không có quyền.", "Your role does not allow this action.");
            add("error.REGION_LOCKED", "Tính năng chưa khả dụng ở khu vực.", "This feature is not available in your region.");
            add("error.ASSET_NOT_READY", "Tài sản đồ họa chưa tải xong.", "The visual assets have not finished downloading.");

            // Điều khoản lần đầu (S04 region_gate)
            add("ui.gate.title", "Chào mừng tới Wings to Light", "Welcome to Wings to Light");
            add("ui.gate.birth", "Năm sinh", "Year of birth");
            add("ui.gate.birth_hint", "Ví dụ 2001", "e.g. 2001");
            add("ui.gate.terms", "Tôi đồng ý với Điều khoản sử dụng", "I agree to the Terms of Service");
            add("ui.gate.privacy", "Tôi đã đọc Chính sách quyền riêng tư", "I have read the Privacy Policy");
            add("ui.gate.read", "Xem", "View");
            add("ui.gate.start", "Bắt đầu", "Start");
            add("ui.gate.note", "Năm sinh chỉ dùng để kiểm tra độ tuổi ngay trên máy, không lưu và không gửi đi.", "Your year of birth is only checked on this device. It is not saved or sent.");
            add("ui.gate.need_birth", "Hãy nhập năm sinh gồm 4 chữ số.", "Enter your 4-digit year of birth.");
            add("ui.gate.need_terms", "Hãy đánh dấu đồng ý Điều khoản sử dụng.", "Please agree to the Terms of Service.");
            add("ui.gate.need_privacy", "Hãy đánh dấu đã đọc Chính sách quyền riêng tư.", "Please confirm you have read the Privacy Policy.");
            add("ui.gate.too_young_title", "Chưa thể chơi", "Can't play yet");
            add("ui.gate.too_young", "Bạn cần lớn hơn để chơi.", "You need to be older to play.");

            // Trang pháp lý
            add("ui.legal.terms.title", "Điều khoản sử dụng", "Terms of Service");
            add("ui.legal.privacy.title", "Chính sách quyền riêng tư", "Privacy Policy");
            add("ui.legal.draft", "Bản tóm tắt cho đợt thử kín, cập nhật 23/12/2026. Bản đầy đủ sẽ được công bố trước khi game mở rộng rãi.", "Summary for the closed test, updated 23 Dec 2026. The full version will be published before the wider release.");
            add("ui.legal.open_web", "Mở bản đầy đủ trên web", "Open the full version online");
            add("ui.legal.terms.1.h", "Chấp nhận", "Acceptance");
            add("ui.legal.terms.1.b", "Khi chơi Wings to Light, bạn đồng ý với điều khoản này và Chính sách quyền riêng tư. Nếu không đồng ý, vui lòng không chơi.", "By playing Wings to Light you agree to these terms and the Privacy Policy. If you do not agree, please do not play.");
            add("ui.legal.terms.2.h", "Độ tuổi", "Age");
            add("ui.legal.terms.2.b", "Bạn phải từ 13 tuổi trở lên. Người chưa đủ tuổi thành niên cần cha mẹ hoặc người giám hộ đồng ý.", "You must be at least 13. If you are a minor where you live, you need permission from a parent or guardian.");
            add("ui.legal.terms.3.h", "Tài khoản và mã mời", "Account and invite code");
            add("ui.legal.terms.3.b", "Giữ kín mã mời của bạn. Không chia sẻ, mua, bán hoặc cho thuê tài khoản. Mỗi tài khoản chỉ chơi trên một thiết bị tại một thời điểm.", "Keep your invite code private. Do not share, buy, sell or rent accounts. An account can be played on one device at a time.");
            add("ui.legal.terms.4.h", "Vật phẩm trong game", "In-game items");
            add("ui.legal.terms.4.b", "Rồng, tài nguyên, kim cương và vật phẩm chỉ dùng trong game, không có giá trị tiền mặt và không quy đổi ra tiền.", "Dragons, resources, diamonds and items are for use in the game only. They have no cash value and cannot be exchanged for money.");
            add("ui.legal.terms.5.h", "Không được làm", "Not allowed");
            add("ui.legal.terms.5.b", "Dùng phần mềm gian lận hoặc bot, can thiệp kết nối, cố ý khai thác lỗi, quấy rối hoặc mạo danh người khác.", "Using cheats or bots, tampering with the connection, deliberately exploiting bugs, harassing or impersonating others.");
            add("ui.legal.terms.6.h", "Bản thử nghiệm", "Test build");
            add("ui.legal.terms.6.b", "Đây là bản thử kín. Game có thể gián đoạn, bảo trì hoặc thay đổi chỉ số để cân bằng. Quyền của người tiêu dùng theo pháp luật vẫn được giữ nguyên.", "This is a closed test. The game may be interrupted, under maintenance or rebalanced. Your legal consumer rights are not affected.");
            add("ui.legal.privacy.1.h", "Máy chủ lưu gì", "What the server stores");
            add("ui.legal.privacy.1.b", "Mã người chơi, tên thủ lĩnh và tiến trình chơi: đảo, rồng, tài nguyên, nhiệm vụ, trận đấu và các thao tác trong game. Dữ liệu này dùng để lưu tiến trình, giữ công bằng và hỗ trợ bạn.", "Your player ID, leader name and game progress: island, dragons, resources, quests, battles and in-game actions. It is used to save progress, keep the game fair and support you.");
            add("ui.legal.privacy.2.h", "Máy của bạn lưu gì", "What your device stores");
            add("ui.legal.privacy.2.b", "Cài đặt, lần bạn đồng ý điều khoản, thao tác đang chờ gửi và mã mời kết bạn trong đường dẫn cài đặt (nếu có). Mã mời vào vương quốc không được lưu.", "Settings, your acceptance of these terms, any action waiting to be sent, and a friend invite from the install link (if any). Your realm invite code is not saved.");
            add("ui.legal.privacy.3.h", "Wings to Light không lấy gì", "What Wings to Light does not collect");
            add("ui.legal.privacy.3.b", "Game không đọc danh bạ, vị trí, ảnh hay micro của bạn. Chúng tôi không bán dữ liệu cá nhân.", "The game does not read your contacts, location, photos or microphone. We do not sell personal data.");
            add("ui.legal.privacy.4.h", "Trẻ em", "Children");
            add("ui.legal.privacy.4.b", "Game dành cho người từ 13 tuổi. Năm sinh bạn nhập chỉ kiểm tra trên máy, không lưu và không gửi đi.", "The game is for players aged 13 and over. The birth year you enter is only checked on your device; it is not saved or sent.");
            add("ui.legal.privacy.5.h", "Xóa dữ liệu", "Deleting your data");
            add("ui.legal.privacy.5.b", "Tài khoản và tiến trình được giữ tới khi bạn yêu cầu xóa. Vào Cài đặt → Hỗ trợ → Xóa tài khoản để tạo yêu cầu.", "Your account and progress are kept until you ask for deletion. Go to Settings → Support → Delete account to create a request.");
            add("ui.legal.privacy.6.h", "Liên hệ", "Contact");
            add("ui.legal.privacy.6.b", "Trong đợt thử kín, hãy liên hệ người đã gửi lời mời thử nghiệm cho bạn.", "During the closed test, contact the person who sent you the test invitation.");

            // Xóa tài khoản (S56 §3)
            add("ui.del.title", "Xóa tài khoản", "Delete account");
            add("ui.del.desc", "Tạo yêu cầu xóa tài khoản và dữ liệu", "Request deletion of your account and data");
            add("ui.del.step", "Bước {n}/3", "Step {n} of 3");
            add("ui.del.1.lead", "Khi yêu cầu được xử lý, những thứ sau sẽ bị xóa và không lấy lại được:", "Once the request is processed, the following is deleted and cannot be recovered:");
            add("ui.del.1.a", "Đảo và mọi công trình", "Your island and all buildings");
            add("ui.del.1.b", "Toàn bộ rồng và trứng", "All dragons and eggs");
            add("ui.del.1.c", "Tài nguyên, kim cương, vật phẩm và trang bị", "Resources, diamonds, items and gear");
            add("ui.del.1.d", "Tên thủ lĩnh, nhiệm vụ và lịch sử trận", "Leader name, quests and battle history");
            add("ui.del.continue", "Tiếp tục", "Continue");
            add("ui.del.2.lead", "Để tránh bấm nhầm, hãy gõ chữ {word} vào ô bên dưới.", "To avoid mistakes, type {word} in the box below.");
            add("ui.del.word", "XÓA", "DELETE");
            add("ui.del.need_word", "Hãy gõ đúng chữ {word}.", "Type {word} exactly.");
            add("ui.del.create", "Tạo yêu cầu", "Create request");
            add("ui.del.3.lead", "Yêu cầu đã sẵn sàng nhưng chưa được gửi.", "Your request is ready but has not been sent yet.");
            add("ui.del.3.body", "Hãy sao chép nội dung dưới đây và gửi cho người đã mời bạn thử nghiệm. Tài khoản vẫn hoạt động cho tới khi yêu cầu được xử lý.", "Copy the text below and send it to the person who invited you to the test. Your account stays active until the request is processed.");
            add("ui.del.3.body_web", "Hãy sao chép nội dung dưới đây rồi gửi qua trang yêu cầu xóa. Tài khoản vẫn hoạt động cho tới khi yêu cầu được xử lý.", "Copy the text below and submit it on the deletion page. Your account stays active until the request is processed.");
            add("ui.del.request", "Yêu cầu xóa tài khoản Wings to Light\nMã người chơi: {id}\nBản game: {v}", "Wings to Light account deletion request\nPlayer ID: {id}\nGame version: {v}");
            add("ui.del.copy", "Sao chép yêu cầu", "Copy request");
            add("ui.del.copied", "Đã sao chép yêu cầu", "Request copied");
            add("ui.del.open_web", "Mở trang xóa", "Open deletion page");
        }
    }
}
