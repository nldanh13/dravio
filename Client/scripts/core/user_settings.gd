extends Node
## Autoload `Settings`: tùy chọn trên máy này. Không có dữ liệu chơi ở đây.

signal changed
## Chỉ cập nhật dáng và lịch đi lại khi người chơi bật hoặc tắt giảm chuyển động.
signal reduced_motion_changed
## Cỡ chữ đổi: thứ đang hiện phải dựng lại vì chữ chiếm chỗ khác.
signal text_scaled

const TEXT_SCALES: Array[float] = [1.0, 1.15, 1.3, 1.5]
const QUALITIES: Array[String] = ["auto", "low", "medium", "high"]
const PATH: String = "user://settings.cfg"

var music_volume: float = 0.7
var sfx_volume: float = 0.8
var voice_volume: float = 0.8
var mute_all: bool = false
var vibration: bool = true
var reduced_motion: bool = false:
	set(value):
		if reduced_motion != value:
			reduced_motion = value
			reduced_motion_changed.emit()
## [Contrast] đổi theme theo tùy chọn này.
var high_contrast: bool = false
## Thêm hoa văn cho thanh chỉ số và tránh cặp đỏ với xanh lá.
var colorblind: bool = false
## Tốc độ phát lại trận: 1, 2 hoặc 4.
var battle_speed: int = 1
## Cách xếp đàn rồng và túi đồ người chơi chọn lần trước.
var herd_sort: String = "level"
var bag_sort: String = "type"
## Cỡ chữ của cả giao diện, một trong [constant TEXT_SCALES].
var text_scale: float = 1.0

## Mức hình của cảnh 3D, một trong [constant QUALITIES]. [PaceKeeper] áp các tùy chọn này.
var quality: String = "auto"
## 30 hoặc 60. Điện thoại mặc định 30 để máy mát và đỡ tốn pin.
var fps: int = 30 if OS.has_feature("mobile") else 60
var battery_saver: bool = false
var auto_performance: bool = true

var _font_sizes: Dictionary[String, int] = {}


func _ready() -> void:
	var file: ConfigFile = ConfigFile.new()
	if file.load(PATH) == OK:
		music_volume = clampf(float(str(file.get_value("audio", "music", music_volume))), 0.0, 1.0)
		sfx_volume = clampf(float(str(file.get_value("audio", "sfx", sfx_volume))), 0.0, 1.0)
		voice_volume = clampf(float(str(file.get_value("audio", "voice", voice_volume))), 0.0, 1.0)
		mute_all = str(file.get_value("audio", "mute_all", false)) == "true"
		vibration = str(file.get_value("audio", "vibration", true)) == "true"
		reduced_motion = str(file.get_value("display", "reduced_motion", false)) == "true"
		set_high_contrast(str(file.get_value("display", "high_contrast", false)) == "true")
		colorblind = str(file.get_value("display", "colorblind", false)) == "true"
		var saved: String = str(file.get_value("display", "quality", quality))
		quality = saved if QUALITIES.has(saved) else quality
		fps = 30 if int(str(file.get_value("display", "fps", fps))) == 30 else 60
		battery_saver = str(file.get_value("display", "battery_saver", false)) == "true"
		auto_performance = str(file.get_value("display", "auto_performance", true)) == "true"
		battle_speed = clampi(int(str(file.get_value("battle", "speed", 1))), 1, 4)
		herd_sort = _one_of(HerdRules.SORTS, str(file.get_value("lists", "herd_sort", herd_sort)))
		bag_sort = _one_of(BagRules.SORTS, str(file.get_value("lists", "bag_sort", bag_sort)))
		set_text_scale(float(str(file.get_value("display", "text_scale", 1.0))))
		I18n.set_language(str(file.get_value("display", "language", "vi")))
	else:
		follow_device(OS.get_locale_language(), DisplayServer.accessibility_should_reduce_animation() > 0, DisplayServer.accessibility_should_increase_contrast() > 0)


static func _one_of(known: Array[String], saved: String) -> String:
	return saved if known.has(saved) else known[0]


## Lần mở đầu tiên thì theo cài đặt của máy (S55 §2); từ khi người chơi đổi gì thì chỉ theo tệp đã lưu.
func follow_device(language: String, calm: bool, contrast: bool) -> void:
	I18n.set_language("vi" if language == "vi" else "en")
	reduced_motion = calm
	set_high_contrast(contrast)


## Nhân mọi cỡ chữ của theme, nên màn nào dùng theme cũng đổi theo.
func set_text_scale(next: float) -> void:
	next = TEXT_SCALES[maxi(0, TEXT_SCALES.find(next))]
	if is_equal_approx(next, text_scale):
		return
	var theme: Theme = ThemeDB.get_project_theme()
	if _font_sizes.is_empty():
		for type: String in theme.get_font_size_type_list():
			_font_sizes[type] = theme.get_font_size("font_size", type)
		_font_sizes[""] = theme.default_font_size
	text_scale = next
	for type: String in _font_sizes:
		if type.is_empty():
			theme.default_font_size = scaled(_font_sizes[type])
		else:
			theme.set_font_size("font_size", type, scaled(_font_sizes[type]))
	text_scaled.emit()


func set_high_contrast(on: bool) -> void:
	high_contrast = on
	Contrast.apply(on)


## Cỡ chữ mà màn hình không còn đủ cao để bày hết một lượt, xem [FitScroll].
func is_large_text() -> bool:
	return text_scale > 1.4


func scaled(font_size: int) -> int:
	return roundi(font_size * text_scale)


func save() -> void:
	var file: ConfigFile = ConfigFile.new()
	file.set_value("audio", "music", music_volume)
	file.set_value("audio", "sfx", sfx_volume)
	file.set_value("audio", "voice", voice_volume)
	file.set_value("audio", "mute_all", mute_all)
	file.set_value("audio", "vibration", vibration)
	file.set_value("display", "reduced_motion", reduced_motion)
	file.set_value("display", "high_contrast", high_contrast)
	file.set_value("display", "colorblind", colorblind)
	file.set_value("display", "text_scale", text_scale)
	file.set_value("display", "language", I18n.locale)
	file.set_value("display", "quality", quality)
	file.set_value("display", "fps", fps)
	file.set_value("display", "battery_saver", battery_saver)
	file.set_value("display", "auto_performance", auto_performance)
	file.set_value("battle", "speed", battle_speed)
	file.set_value("lists", "herd_sort", herd_sort)
	file.set_value("lists", "bag_sort", bag_sort)
	file.save(PATH)
	changed.emit()
