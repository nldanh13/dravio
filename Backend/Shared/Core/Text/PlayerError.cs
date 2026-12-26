using System;
using System.Collections.Generic;

namespace WingsToLight.Core.Text
{
    /// <summary>
    /// Đường duy nhất đổi mã lỗi thành chữ cho người chơi. Mã có trong error_catalog dùng <c>error.&lt;mã&gt;</c>; mã của lớp kết nối
    /// và bản lưu có câu riêng; mã lạ hoặc câu còn tham số chưa điền thì về một câu chung. Không bao giờ trả lại chính mã lỗi.
    /// </summary>
    public static class PlayerError
    {
        public const string FallbackKey = "ui.error.generic";

        static readonly Dictionary<string, string> Transport = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "DISCONNECTED", "error.OFFLINE" },
            { "SERVER_BUSY", "ui.campaign.server_busy" },
            { "SERVER_ERROR", "ui.error.server" },
            { "MAINTENANCE", "ui.error.maintenance" },
            { "SERVER_MISSING", "ui.campaign.missing" },
            { "REALTIME_UNAVAILABLE", "ui.campaign.realtime_failed" },
            { "CLIENT_UPDATE_REQUIRED", "ui.sys.force_update_body" },
            { "CONFIG_UPDATE_REQUIRED", "error.VERSION_MISMATCH" },
            { "AUTH_REQUIRED", "ui.sys.auth_required_body" },
            { "SESSION_IN_USE", "ui.sys.session_in_use_body" },
            { "SYNC_BLOCKED", "ui.sys.sync_blocked_body" },
            { "SAVE_INVALID", "ui.campaign.damaged" },
            { "SAVE_UNAVAILABLE", "ui.campaign.locked" },
            { "PENDING_STORAGE", "ui.campaign.pending_storage" },
            { "PENDING_SUPERSEDED", "ui.campaign.pending_superseded" },
        };

        /// <summary>Khóa chữ luôn có trong bảng.</summary>
        public static string Key(string code)
        {
            if (string.IsNullOrEmpty(code)) return FallbackKey;
            if (Transport.TryGetValue(code, out var known)) return known;
            string key = "error." + code;
            // Câu có {tham số} cần dữ liệu đi kèm; thiếu thì người chơi sẽ thấy dấu ngoặc nhọn.
            return Loc.Has(key) && Loc.Get(key, Lang.Vi).IndexOf('{') < 0 ? key : FallbackKey;
        }

        public static string Text(string code) => Text(code, Loc.Current);
        public static string Text(string code, Lang lang) => Loc.Get(Key(code), lang);

        /// <summary>Tiêu đề hộp lỗi lúc khởi động.</summary>
        public static string TitleKey(string code)
        {
            switch (code)
            {
                case "DISCONNECTED":
                case "REALTIME_UNAVAILABLE": return "ui.sys.offline_title";
                case "MAINTENANCE": return "ui.sys.maintenance_title";
                case "CLIENT_UPDATE_REQUIRED": return "ui.sys.force_update_title";
                case "SESSION_IN_USE": return "ui.sys.session_in_use_title";
                case "SESSION_REPLACED": return "ui.sys.session_replaced_title";
                case "AUTH_REQUIRED": return "ui.sys.auth_required_title";
                default: return "ui.launch.error_title";
            }
        }
    }
}
