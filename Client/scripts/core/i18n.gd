extends Node
## Autoload `I18n`: chữ vi/en, định dạng số và thời gian. Thiếu khóa thì trả chính khóa để test bắt được.

signal language_changed(locale: String)

const STRINGS: String = "res://data/strings.json"
const LOCALES: Array[String] = ["vi", "en"]
const TRANSPORT_ERRORS: Dictionary[String, String] = {
	"DISCONNECTED": "error.OFFLINE",
	"SERVER_BUSY": "ui.campaign.server_busy",
	"SERVER_ERROR": "ui.error.server",
	"CLIENT_UPDATE_REQUIRED": "ui.sys.force_update_body",
	"AUTH_REQUIRED": "ui.sys.auth_required_body",
	"SESSION_IN_USE": "ui.sys.session_in_use_body",
	"SYNC_BLOCKED": "ui.sys.sync_blocked_body",
	"SAVE_INVALID": "ui.campaign.damaged",
	"SAVE_UNAVAILABLE": "ui.campaign.locked",
	"PENDING_STORAGE": "ui.campaign.pending_storage",
	"PENDING_SUPERSEDED": "ui.campaign.pending_superseded",
}

const MONTHS: Array[String] = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]

## Kéo dài mọi câu trong bảng chữ để kiểm tràn khi dịch, ví dụ 0.4 là dài thêm 40%. Chỉ test đặt.
static var stretch: float = 0.0

var locale: String = "vi"
var _table: Dictionary[String, PackedStringArray] = {}


func _ready() -> void:
	var source: JSON = load(STRINGS)
	var rows: Dictionary = source.data
	for key: String in rows:
		var row: Array = rows[key]
		_table[key] = PackedStringArray([str(row[0]), str(row[1])])


func set_language(next: String) -> void:
	if next == locale or not LOCALES.has(next):
		return
	locale = next
	language_changed.emit(next)


func has_key(key: String) -> bool:
	return _table.has(key)


## Lấy chữ và thay tham số dạng {tên}. Bản tiếng Anh viết "{n} {n|dragon|dragons}" thì số 1 lấy từ trước, số khác lấy từ sau.
func t(key: String, args: Dictionary[String, String] = {}) -> String:
	if not _table.has(key):
		return key
	var text: String = _table[key][0 if locale == "vi" else 1]
	for argument: String in args:
		text = _count_words(text, argument, args[argument]).replace("{" + argument + "}", args[argument])
	return text if stretch <= 0.0 else text + "n".repeat(ceili(text.length() * stretch))


static func _count_words(text: String, argument: String, value: String) -> String:
	var head: String = "{" + argument + "|"
	var at: int = text.find(head)
	while at >= 0:
		var end: int = text.find("}", at)
		var words: PackedStringArray = text.substr(at + head.length(), end - at - head.length()).split("|")
		var word: String = words[0 if value == "1" else 1]
		text = text.left(at) + word + text.substr(end + 1)
		at = text.find(head, at + word.length())
	return text


func name_of(value: Text2) -> String:
	return value.for_locale(locale)


## Mã lỗi thành câu cho người chơi. Mã lạ hoặc câu còn tham số trống thì về một câu chung.
func error_text(code: String) -> String:
	var key: String = TRANSPORT_ERRORS.get(code, "error." + code)
	if not _table.has(key) or _table[key][0].contains("{"):
		key = "ui.error.generic"
	return t(key)


func number(value: int) -> String:
	var digits: String = str(absi(value))
	var separator: String = "." if locale == "vi" else ","
	var out: String = ""
	while digits.length() > 3:
		out = separator + digits.right(3) + out
		digits = digits.left(-3)
	return ("-" if value < 0 else "") + digits + out


## Số trên HUD: dưới 10.000 đủ số; từ đó rút gọn K, M và làm tròn xuống một chữ số thập phân.
## Chỗ hẹp thì hạ [param from] để rút gọn sớm hơn, và tắt [param decimal] để bỏ phần lẻ.
func compact(value: int, from: int = 10000, decimal: bool = true) -> String:
	if absi(value) < from:
		return number(value)
	var unit: int = 1000000 if absi(value) >= 1000000 else 1000
	var tenths: int = absi(value) / (unit / 10)
	var out: String = number(tenths / 10)
	if decimal and tenths % 10 != 0:
		out += ("," if locale == "vi" else ".") + str(tenths % 10)
	return ("-" if value < 0 else "") + out + ("M" if unit == 1000000 else "K")


func countdown(seconds: int) -> String:
	var left: int = maxi(0, seconds)
	var vi: bool = locale == "vi"
	if left >= 86400:
		return ("%dn %dg" if vi else "%dd %dh") % [left / 86400, left % 86400 / 3600]
	if left >= 3600:
		return ("%dg %dp" if vi else "%dh %dm") % [left / 3600, left % 3600 / 60]
	return "%02d:%02d" % [left / 60, left % 60]


## Giờ và phút theo đồng hồ của máy người chơi.
func clock(unix: int) -> String:
	var bias: int = Time.get_time_zone_from_system()["bias"]
	var time: Dictionary = Time.get_time_dict_from_unix_time(unix + bias * 60)
	return "%02d:%02d" % [time["hour"], time["minute"]]


## Ngày và tháng theo đồng hồ của máy người chơi.
func day(unix: int) -> String:
	var bias: int = Time.get_time_zone_from_system()["bias"]
	var date: Dictionary = Time.get_date_dict_from_unix_time(unix + bias * 60)
	return "%d/%d" % [date["day"], date["month"]] if locale == "vi" else "%s %d" % [MONTHS[date["month"] - 1], date["day"]]


## Độ dài cố định (giá thời gian), gọn hơn đồng hồ đếm ngược.
func duration(seconds: int) -> String:
	if seconds >= 3600:
		return countdown(seconds)
	var unit: String = "p" if locale == "vi" else "m"
	if seconds < 60:
		return "%ds" % maxi(0, seconds)
	return "%d%s" % [seconds / 60, unit] if seconds % 60 == 0 else "%d%s %ds" % [seconds / 60, unit, seconds % 60]


## Số lẻ tối đa hai chữ số, bỏ số 0 thừa.
func decimal(value: float) -> String:
	var text: String = ("%.2f" % value).rstrip("0").rstrip(".")
	return text.replace(".", ",") if locale == "vi" else text


## Tuổi của một sự việc: phút, giờ, ngày, làm tròn xuống.
func ago(seconds: int) -> String:
	if seconds < 3600:
		return t("ui.time.minutes", {"n": str(maxi(1, seconds / 60))})
	if seconds < 86400:
		return t("ui.time.hours", {"n": str(seconds / 3600)})
	return t("ui.time.days", {"n": str(seconds / 86400)})
